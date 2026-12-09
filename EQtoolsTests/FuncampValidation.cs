using EQTool.ViewModels.MobInfoComponents;
using EQToolShared;
using EQToolShared.P99Wiki;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace EQtoolsTests
{
    /// <summary>
    /// Checks FuncampWikiParser, FuncampWikiClient and the funcamp URLs against the live p99.funcamp.net.
    /// Skipped unless EQTOOL_FUNCAMP_DIR names the output folder of FuncampSpotCheck.ps1 (it reads the
    /// pages saved there); EQTOOL_FUNCAMP_OFFLINE=1 checks only those saved pages, with no requests.
    /// Writes validation.txt to that folder. The report holds page names, counts and value shapes
    /// (runs of words as "a", numbers as "9"), not page text.
    /// </summary>
    [TestClass]
    public class FuncampValidation
    {
        private static readonly string[] Markers = { "<", ">", "[[", "]]", "{{", "}}", "|", "&#", "&amp;", "&nbsp;", "^", "\n" };

        private static readonly (string Name, string Zone)[] SpecialCases =
        {
            ("Fippy Darkpaw", null),
            ("a large rat", null),
            ("a Sarnak revenant", null),
            ("Ualkic Fe`Dhar", null),
            ("Orc Legionnaire", "crushbone"),
            ("Orc Legionnaire", "oasis"),
            ("Orc Legionnaire", null),
            ("an ancient cyclops", "oot"),
            ("an ancient cyclops", "sro"),
            ("Cazic Thule", null),
            ("Innoruuk", null),
            ("Bristlebane", null),
            ("Snitch", null),
            ("Snitch", "mischiefplane"),
            ("Not A Real Mob Name", null),
        };

        // Pages EQTool links to from the mob window: items (some with colons), factions, quests, spells.
        private static readonly string[] LinkTitles = { "Spell: Lull", "Patch of Gnoll Fur", "Sabertooths of Blackburrow", "Lava Breath", "Necromancer Epic Quest" };

        [TestMethod]
        [TestCategory("FuncampLive")]
        public async Task ValidateAgainstFuncamp()
        {
            var dir = Environment.GetEnvironmentVariable("EQTOOL_FUNCAMP_DIR");
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                Assert.Inconclusive("Set EQTOOL_FUNCAMP_DIR to the FuncampSpotCheck.ps1 output folder to run this.");
                return;
            }
            var sweepCount = int.TryParse(Environment.GetEnvironmentVariable("EQTOOL_FUNCAMP_SWEEP"), out var n) ? n : 300;

            var report = new StringBuilder();
            var reportPath = Path.Combine(dir, "validation.txt");
            using var http = new HttpClient(new ThrottleHandler(TimeSpan.FromMilliseconds(400))) { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.Add("User-Agent", "EQTool-SpotCheck/1.0");
            var client = new FuncampWikiClient(http);
            try
            {
                _ = report.AppendLine($"# funcamp validation  {DateTime.Now:yyyy-MM-dd HH:mm}");
                _ = report.AppendLine("Shapes: runs of words = a, numbers = 9. Flagged = value still holds markup (<, [[, {{, |, entities, line breaks).");
                _ = report.AppendLine();
                CheckSavedPages(Path.Combine(dir, "pages"), report);
                if (Environment.GetEnvironmentVariable("EQTOOL_FUNCAMP_OFFLINE") != "1")
                {
                    await SweepAsync(client, sweepCount, report);
                    await CheckSpecialCasesAsync(client, report);
                    await CheckUrlsAsync(client, http, report);
                }
            }
            catch (Exception e)
            {
                _ = report.AppendLine().AppendLine($"STOPPED: {e.GetType().Name}: {e.Message}");
                throw;
            }
            finally
            {
                File.WriteAllText(reportPath, report.ToString());
            }
        }

        private static void CheckSavedPages(string pagesDir, StringBuilder report)
        {
            var files = Directory.Exists(pagesDir)
                ? Directory.GetFiles(pagesDir, "*.html").OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToList()
                : new List<string>();
            var stats = new MobStats();
            var kinds = new SortedDictionary<string, int>();
            var lines = new List<string>();
            foreach (var file in files)
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                var cut = fileName.IndexOf("__", StringComparison.Ordinal);
                var requested = (cut > 0 ? fileName.Substring(0, cut) : fileName).Replace('_', ' ');
                try
                {
                    var page = FuncampWikiParser.Parse(File.ReadAllText(file), requested);
                    Increment(kinds, page.Kind.ToString());
                    lines.Add(page.Kind == WikiPageKind.Mob
                        ? $"{fileName} | Mob | {page.PageName} | {stats.Add(page.Wikitext)}"
                        : $"{fileName} | {page.Kind} | {page.PageName} | links: {string.Join(" ; ", page.DisambiguationTitles)}");
                }
                catch (Exception e)
                {
                    Increment(kinds, "EXCEPTION");
                    lines.Add($"{fileName} | EXCEPTION {e.GetType().Name}: {e.Message}");
                }
            }

            _ = report.AppendLine($"## A. Saved pages ({files.Count} files in {pagesDir})");
            _ = report.AppendLine("Kinds: " + string.Join(", ", kinds.Select(a => $"{a.Key} {a.Value}")));
            stats.Write(report);
            _ = report.AppendLine("Per page:");
            foreach (var line in lines)
            {
                _ = report.AppendLine("    " + line);
            }
            _ = report.AppendLine();
        }

        private static async Task SweepAsync(FuncampWikiClient client, int count, StringBuilder report)
        {
            var names = MasterNPCList.NPCs
                .Select(a => a.Trim())
                .Where(a => a.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(a => a, StringComparer.Ordinal)
                .ToList();
            var random = new Random(4242);
            var sample = names.OrderBy(_ => random.Next()).Take(count).ToList();
            var textInfo = new CultureInfo("en-US", false).TextInfo;

            var stats = new MobStats();
            var mobs = 0;
            var viaDisambiguation = new List<string>();
            var notFound = new List<string>();
            var otherPages = new List<string>();
            var unresolved = new List<string>();
            var alternateHits = new List<string>();
            var errors = new List<string>();
            var lowerFirst = sample.Count(a => char.IsLower(a[0]));
            var lowerFirstFound = 0;

            foreach (var name in sample)
            {
                try
                {
                    var page = await client.GetPageAsync(FuncampWikiClient.MapSpecialNames(name, null));
                    if (page == null)
                    {
                        notFound.Add(name);
                        foreach (var (kind, title) in Alternates(name, textInfo))
                        {
                            var alternate = await client.GetPageAsync(title);
                            if (alternate != null)
                            {
                                alternateHits.Add($"{name} -> {kind}: {FuncampWikiClient.ToPageTitle(title)} ({alternate.Kind}, page {alternate.PageName})");
                            }
                        }
                        continue;
                    }

                    if (char.IsLower(name[0]))
                    {
                        lowerFirstFound++;
                    }

                    if (page.Kind == WikiPageKind.Mob)
                    {
                        mobs++;
                        _ = stats.Add(page.Wikitext);
                    }
                    else if (page.Kind == WikiPageKind.Disambiguation)
                    {
                        var chosen = WikiDisambiguation.Choose(page.DisambiguationTitles, null);
                        var target = string.IsNullOrWhiteSpace(chosen) ? null : await client.GetPageAsync(chosen);
                        if (target?.Kind == WikiPageKind.Mob)
                        {
                            _ = stats.Add(target.Wikitext);
                            viaDisambiguation.Add($"{name} -> {page.PageName} -> {target.PageName}");
                        }
                        else
                        {
                            unresolved.Add($"{name} -> {page.PageName} -> {chosen ?? "(nothing chosen)"} ({target?.Kind.ToString() ?? "404"}) of [{string.Join(" ; ", page.DisambiguationTitles)}]");
                        }
                    }
                    else
                    {
                        otherPages.Add($"{name} -> {page.PageName}");
                    }
                }
                catch (Exception e)
                {
                    errors.Add($"{name}: {e.GetType().Name}: {e.Message}");
                }
            }

            _ = report.AppendLine($"## B. Casing sweep: {sample.Count} random NPC names, live, production lookup (first letter upper-cased)");
            _ = report.AppendLine($"Mob page: {mobs}   via disambiguation: {viaDisambiguation.Count}   other page: {otherPages.Count}   disambiguation not resolved: {unresolved.Count}   404: {notFound.Count}   errors: {errors.Count}");
            _ = report.AppendLine($"Names starting lowercase: {lowerFirst}, found: {lowerFirstFound}");
            _ = report.AppendLine($"404s retried with Title Case / rest lower-cased / backtick as apostrophe: {alternateHits.Count} found that way");
            WriteList(report, "Found only by an alternate casing (these would be missed)", alternateHits);
            WriteList(report, "Resolved through disambiguation", viaDisambiguation);
            WriteList(report, "Disambiguation not resolved", unresolved);
            WriteList(report, "Other pages (not mobs)", otherPages);
            WriteList(report, "Errors", errors);
            WriteList(report, "404 with every casing", notFound);
            _ = report.AppendLine("Mob pages found in the sweep:");
            stats.Write(report);
            _ = report.AppendLine();
        }

        private static IEnumerable<(string Kind, string Title)> Alternates(string name, TextInfo textInfo)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal) { FuncampWikiClient.ToPageTitle(name) };
            var candidates = new[]
            {
                ("TitleCase", textInfo.ToTitleCase(name)),
                ("RestLower", char.ToUpperInvariant(name[0]) + name.Substring(1).ToLowerInvariant()),
                ("Apostrophe", name.Replace('`', '\'')),
            };
            foreach (var (kind, title) in candidates)
            {
                if (seen.Add(FuncampWikiClient.ToPageTitle(title)))
                {
                    yield return (kind, title);
                }
            }
        }

        private static async Task CheckSpecialCasesAsync(FuncampWikiClient client, StringBuilder report)
        {
            _ = report.AppendLine("## C. Special cases, live, full lookup (FuncampWikiClient.LookupAsync)");
            _ = report.AppendLine("    name | zone | found | page | zone-specific | name / race / level / loot count in EQTool");
            foreach (var (name, zone) in SpecialCases)
            {
                try
                {
                    var result = await client.LookupAsync(name, zone);
                    var model = result.Found ? new MobInfoViewModel { Results = result.Wikitext } : null;
                    var parsed = model == null ? "-" : $"{Shape(model.Name)} / {Shape(model.Race)} / {Shape(model.Level)} / {model.KnownLoot.Count}";
                    _ = report.AppendLine($"    {name} | {zone ?? "-"} | {result.Found} | {result.PageName} | {result.ZoneSpecific} | {parsed}");
                }
                catch (Exception e)
                {
                    _ = report.AppendLine($"    {name} | {zone ?? "-"} | ERROR {e.GetType().Name}: {e.Message}");
                }
            }
            _ = report.AppendLine();
        }

        private static async Task CheckUrlsAsync(FuncampWikiClient client, HttpClient http, StringBuilder report)
        {
            _ = report.AppendLine("## D. URLs EQTool now opens or loads");
            var fippy = await client.LookupAsync("Fippy Darkpaw", null);
            var model = new MobInfoViewModel { Results = fippy.Wikitext };
            var urls = new List<(string What, string Url)> { ("mob page", model.Url), ("mob image", model.ImageUrl) };
            urls.AddRange(model.KnownLoot.Where(a => !string.IsNullOrEmpty(a.Url)).Take(2).Select(a => ("loot link", a.Url)));
            urls.AddRange(model.Factions.Where(a => !string.IsNullOrEmpty(a.Url)).Take(1).Select(a => ("faction link", a.Url)));
            urls.AddRange(LinkTitles.Select(a => ("link", FuncampWikiClient.ToUrl(a))));
            foreach (var (what, url) in urls)
            {
                if (string.IsNullOrEmpty(url))
                {
                    _ = report.AppendLine($"    {what}: (empty)");
                    continue;
                }
                try
                {
                    using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                    _ = report.AppendLine($"    {what}: {(int)response.StatusCode} {response.Content.Headers.ContentType?.MediaType} {url}");
                }
                catch (Exception e)
                {
                    _ = report.AppendLine($"    {what}: ERROR {e.GetType().Name}: {e.Message} {url}");
                }
            }
            _ = report.AppendLine();
        }

        private static void WriteList(StringBuilder report, string title, List<string> items)
        {
            _ = report.AppendLine($"{title}: {items.Count}");
            foreach (var item in items)
            {
                _ = report.AppendLine("    " + item);
            }
        }

        private static void Increment<TKey>(IDictionary<TKey, int> counts, TKey key)
        {
            counts[key] = counts.TryGetValue(key, out var value) ? value + 1 : 1;
        }

        private static string Shape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "(empty)";
            }
            var shape = Regex.Replace(value, @"\s+", " ").Trim();
            shape = Regex.Replace(shape, @"[A-Za-z]+(?:[\s'`\-]+[A-Za-z]+)*", "a");
            shape = Regex.Replace(shape, @"\d+(?:[.,]\d+)*", "9");
            return shape.Length > 40 ? shape.Substring(0, 40) + "..." : shape;
        }

        /// <summary>Field fill rates, markup leftovers and value shapes of mob pages, as EQTool parses them.</summary>
        private sealed class MobStats
        {
            private int pages;
            private readonly SortedDictionary<string, int> filled = new SortedDictionary<string, int>();
            private readonly SortedDictionary<string, int> flagged = new SortedDictionary<string, int>();
            private readonly SortedDictionary<string, int> listItems = new SortedDictionary<string, int>();
            private readonly SortedDictionary<string, int> listLinks = new SortedDictionary<string, int>();
            private readonly SortedDictionary<string, Dictionary<string, int>> shapes = new SortedDictionary<string, Dictionary<string, int>>();

            public string Add(string wikitext)
            {
                pages++;
                var model = new MobInfoViewModel { Results = wikitext };
                var missing = new List<string>();
                var flags = new HashSet<string>();
                foreach (var (field, value) in Fields(model))
                {
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        missing.Add(field);
                        continue;
                    }
                    Increment(filled, field);
                    CountShape(field, value);
                    if (Markers.Any(value.Contains) && flags.Add(field))
                    {
                        Increment(flagged, field);
                    }
                }

                var counts = new List<string>();
                foreach (var (list, items) in Lists(model))
                {
                    var linked = items.Count(a => !string.IsNullOrEmpty(a.Url));
                    counts.Add($"{list} {items.Count}" + (linked > 0 ? $" ({linked} linked)" : string.Empty));
                    foreach (var item in items)
                    {
                        Increment(listItems, list);
                        if (!string.IsNullOrEmpty(item.Url))
                        {
                            Increment(listLinks, list);
                        }
                        CountShape(list, Shape(item.Name) + (string.IsNullOrEmpty(item.Url) ? string.Empty : "  [link]"));
                        if ((string.IsNullOrWhiteSpace(item.Name) || Markers.Any(item.Name.Contains)) && flags.Add(list))
                        {
                            Increment(flagged, list);
                        }
                    }
                }

                return $"missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))} | {string.Join(", ", counts)} | flagged: {(flags.Count == 0 ? "none" : string.Join(", ", flags))}";
            }

            public void Write(StringBuilder report)
            {
                _ = report.AppendLine($"Mob pages: {pages}");
                _ = report.AppendLine("Fields filled (of mob pages), flagged count, top value shapes:");
                foreach (var field in Fields(new MobInfoViewModel()).Select(a => a.Field))
                {
                    var top = shapes.TryGetValue(field, out var s) ? string.Join("  |  ", s.OrderByDescending(a => a.Value).Take(4).Select(a => $"{a.Value}x {a.Key}")) : string.Empty;
                    _ = report.AppendLine($"    {field}: {Get(filled, field)}/{pages}, flagged {Get(flagged, field)}   {top}");
                }
                _ = report.AppendLine("Lists: items, linked items, flagged pages, top item shapes:");
                foreach (var list in Lists(new MobInfoViewModel()).Select(a => a.List))
                {
                    var top = shapes.TryGetValue(list, out var s) ? string.Join("  |  ", s.OrderByDescending(a => a.Value).Take(5).Select(a => $"{a.Value}x {a.Key}")) : string.Empty;
                    _ = report.AppendLine($"    {list}: {Get(listItems, list)} items, {Get(listLinks, list)} linked, flagged {Get(flagged, list)}   {top}");
                }
            }

            private void CountShape(string field, string value)
            {
                if (!shapes.TryGetValue(field, out var counts))
                {
                    counts = new Dictionary<string, int>();
                    shapes[field] = counts;
                }
                var shape = value.EndsWith("  [link]", StringComparison.Ordinal) ? value : Shape(value);
                Increment(counts, shape);
            }

            private static int Get(SortedDictionary<string, int> counts, string key)
            {
                return counts.TryGetValue(key, out var value) ? value : 0;
            }

            private static IEnumerable<(string Field, string Value)> Fields(MobInfoViewModel m)
            {
                yield return ("Name", m.Name);
                yield return ("Race", m.Race);
                yield return ("Class", m.Class);
                yield return ("Level", m.Level);
                yield return ("AC", m.AC);
                yield return ("HP", m.HP);
                yield return ("HPRegen", m.HPRegen);
                yield return ("ManaRegen", m.ManaRegen);
                yield return ("AttacksPerRound", m.AttacksPerRound);
                yield return ("AttackSpeed", m.AttackSpeed);
                yield return ("DamagePerHit", m.DamagePerHit);
                yield return ("AgroRadius", m.AgroRadius);
                yield return ("RunSpeed", m.RunSpeed);
                yield return ("Url", m.Url);
                yield return ("ImageUrl", m.ImageUrl);
            }

            private static IEnumerable<(string List, List<TestUriViewModel> Items)> Lists(MobInfoViewModel m)
            {
                yield return ("Specials", m.Specials.Cast<TestUriViewModel>().ToList());
                yield return ("KnownLoot", m.KnownLoot.Cast<TestUriViewModel>().ToList());
                yield return ("Factions", m.Factions.Cast<TestUriViewModel>().ToList());
                yield return ("OpposingFactions", m.OpposingFactions.Cast<TestUriViewModel>().ToList());
                yield return ("RelatedQuests", m.RelatedQuests.Cast<TestUriViewModel>().ToList());
            }
        }

        /// <summary>Spaces requests out so the run stays gentle on the site.</summary>
        private sealed class ThrottleHandler : DelegatingHandler
        {
            private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
            private readonly TimeSpan spacing;
            private DateTime next = DateTime.MinValue;

            public ThrottleHandler(TimeSpan spacing) : base(new HttpClientHandler())
            {
                this.spacing = spacing;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                await gate.WaitAsync(cancellationToken);
                try
                {
                    var wait = next - DateTime.UtcNow;
                    if (wait > TimeSpan.Zero)
                    {
                        await Task.Delay(wait, cancellationToken);
                    }
                    next = DateTime.UtcNow + spacing;
                }
                finally
                {
                    _ = gate.Release();
                }
                return await base.SendAsync(request, cancellationToken);
            }
        }
    }
}

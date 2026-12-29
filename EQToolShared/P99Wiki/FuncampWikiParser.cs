using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EQToolShared.P99Wiki
{
    public enum WikiPageKind
    {
        /// <summary>Neither a mob page nor a page that links to more specific mob pages.</summary>
        Other,

        /// <summary>A mob page, converted to wikitext.</summary>
        Mob,

        /// <summary>No mob stats, but links to pages named "Name (Something)".</summary>
        Disambiguation
    }

    public sealed class WikiPage
    {
        public WikiPageKind Kind { get; set; }

        /// <summary>The page's own title from mw.config, such as A_Large_Rat.</summary>
        public string PageName { get; set; } = string.Empty;

        /// <summary>Namedmobpage wikitext for EQTool's mob window, when Kind is Mob.</summary>
        public string Wikitext { get; set; } = string.Empty;

        /// <summary>Titles of the more specific pages, when Kind is Disambiguation.</summary>
        public List<string> DisambiguationTitles { get; } = new List<string>();
    }

    /// <summary>
    /// Reads pages of p99.funcamp.net, a static copy of the P99 wiki. The copy serves only rendered
    /// MediaWiki HTML, so mob pages are converted back into the Namedmobpage wikitext that
    /// wiki.project1999.com returned for ?action=raw. That wikitext is what EQTool's MobInfoViewModel
    /// parses, so installed copies of EQTool keep working unchanged.
    /// </summary>
    public static class FuncampWikiParser
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant;

        private static readonly Regex StartTagName = new Regex(@"\G<([a-zA-Z][a-zA-Z0-9]*)", Options);
        private static readonly Regex PageNameRegex = new Regex(@"""wgPageName""\s*:\s*""((?:[^""\\]|\\.)*)""", Options);
        private static readonly Regex RowRegex = new Regex(@"<tr\b[^>]*>(.*?)</tr>", Options);
        private static readonly Regex HeaderCellRegex = new Regex(@"<th\b[^>]*>(.*?)</th>", Options);
        private static readonly Regex DataCellRegex = new Regex(@"<td\b[^>]*>(.*)</td>", Options);
        private static readonly Regex LabelRegex = new Regex(@"<b>(.*?)</b>", Options);
        private static readonly Regex DdbRegex = new Regex(@"<span\b[^>]*\bclass=""ddb""[^>]*>(.*?)</span>", Options);
        private static readonly Regex RarityRegex = new Regex(@"<span\b[^>]*\bclass=""drare""[^>]*>(.*?)</span>", Options);
        private static readonly Regex TooltipStartRegex = new Regex(@"<span\b[^>]*\bclass=""hb""", Options);
        private static readonly Regex HeadingRegex = new Regex(@"<h([1-6])\b[^>]*>(.*?)</h\1>", Options);
        private static readonly Regex IdRegex = new Regex(@"\bid=""([^""]+)""", Options);
        private static readonly Regex LinkRegex = new Regex(@"<a\b([^>]*)>(.*?)</a>", Options);
        private static readonly Regex AutonumberLinkRegex = new Regex(@"<a\b[^>]*\bclass=""[^""]*\bautonumber\b[^""]*""[^>]*>.*?</a>", Options);
        private static readonly Regex TitleAttributeRegex = new Regex(@"\btitle=""([^""]*)""", Options);
        private static readonly Regex HrefAttributeRegex = new Regex(@"\bhref=""([^""]*)""", Options);
        private static readonly Regex ImageLinkRegex = new Regex(@"<a\b[^>]*\bclass=""image""[^>]*>", Options);
        private static readonly Regex NamespaceHrefRegex = new Regex(@"^/(File|Image|Category|Special|Template|Help|User|Project1999|MediaWiki)(_talk)?:", Options);
        private static readonly Regex RedirectClassRegex = new Regex(@"\bclass=""[^""]*\bmw-redirect\b", Options);
        private static readonly Regex SavedFileHrefRegex = new Regex(@"^([^/#?]+)\.html(?:#.*)?$", Options);
        private static readonly Regex TableStartRegex = new Regex(@"<table\b", Options);
        private static readonly Regex ListStartRegex = new Regex(@"<(?:ul|ol)\b", Options);
        private static readonly Regex ListItemStartRegex = new Regex(@"<li\b", Options);
        private static readonly Regex ListTagRegex = new Regex(@"<(/?)(li|ul|ol)\b[^>]*>", Options);
        private static readonly Regex BlockTagRegex = new Regex(@"<(?:br|/?p|/?div|/?li|/?ul|/?ol|/?tr|/?td|/?th|/?dl|/?dt|/?dd)\b[^>]*>", Options);
        private static readonly Regex TagRegex = new Regex(@"<[^>]*>", Options);
        private static readonly Regex SpacesRegex = new Regex(@"\s+", Options);
        private static readonly ConcurrentDictionary<string, Regex> ElementTagRegexes = new ConcurrentDictionary<string, Regex>(StringComparer.OrdinalIgnoreCase);

        // Stats box labels whose wikitext keys are not simply the label in lower case with underscores.
        private static readonly Dictionary<string, string> StatKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["AC"] = "AC",
            ["HP"] = "HP",
            ["HP regen"] = "HP_regen",
        };

        public static WikiPage Parse(string html, string requestedName)
        {
            var page = new WikiPage();
            if (string.IsNullOrEmpty(html))
            {
                return page;
            }

            page.PageName = ReadPageName(html);
            var content = ReadContent(html);
            var statsIndex = content.IndexOf("mobStatsBox", StringComparison.Ordinal);
            if (statsIndex >= 0)
            {
                var table = GetElementAt(content, content.LastIndexOf("<table", statsIndex, StringComparison.OrdinalIgnoreCase));
                page.Kind = WikiPageKind.Mob;
                page.Wikitext = BuildWikitext(content, table, page.PageName);
                return page;
            }

            page.DisambiguationTitles.AddRange(FindDisambiguationTitles(content, requestedName, page.PageName));
            page.Kind = page.DisambiguationTitles.Count > 0 ? WikiPageKind.Disambiguation : WikiPageKind.Other;
            return page;
        }

        // Stats that wiki.project1999.com wikitext has but rendered pages, and so the copy, never show.
        private static readonly string[] UnshownStats = { "agro_radius", "run_speed", "mana_regen" };

        // Every mob page has these; one that loses them was cut short or no longer matches this parser.
        private static readonly string[] EssentialFields = { "race", "class", "level" };

        /// <summary>
        /// Whether a page's new wikitext may replace the old: it names the mob and has not lost its
        /// essential stats or all of its loot. Old wikitext may be "", when there is nothing to lose.
        /// </summary>
        public static bool IsGoodReplacement(string oldWikitext, string newWikitext)
        {
            return ReadField(newWikitext, "name").Length > 0
                && EssentialFields.All(a => ReadField(oldWikitext, a).Length == 0 || ReadField(newWikitext, a).Length > 0)
                && (!HasLinkedLoot(oldWikitext) || HasLinkedLoot(newWikitext));
        }

        private static bool HasLinkedLoot(string wikitext)
        {
            return Regex.IsMatch(wikitext ?? string.Empty, @"\|[ \t]*known_loot[ \t]*=[^|]*?(?:\{\{:|\[\[)", RegexOptions.CultureInvariant);
        }

        // The value on a field's own line, or "" when it is missing or empty.
        private static string ReadField(string wikitext, string key)
        {
            var value = Regex.Match(wikitext ?? string.Empty, @"\|[ \t]*" + key + @"[ \t]*=[ \t]*([^|}\r\n]+)", RegexOptions.CultureInvariant);
            return value.Success ? value.Groups[1].Value.Trim() : string.Empty;
        }

        /// <summary>
        /// Adds the stats the copy cannot supply to a page's new wikitext, from the wikitext it replaces.
        /// </summary>
        public static string KeepUnshownStats(string oldWikitext, string newWikitext)
        {
            var end = newWikitext.LastIndexOf("}}", StringComparison.Ordinal);
            if (end < 0)
            {
                return newWikitext;
            }

            var kept = new StringBuilder();
            foreach (var key in UnshownStats)
            {
                var value = ReadField(oldWikitext, key);
                if (value.Length > 0)
                {
                    AppendField(kept, key, value);
                }
            }
            return newWikitext.Insert(end, kept.ToString());
        }

        private static string BuildWikitext(string content, string statsTable, string pageName)
        {
            // A pet's stats stand in a table of their own inside the mob's.
            var rowsStart = statsTable.IndexOf('>') + 1;
            statsTable = RemoveElements(statsTable.Substring(rowsStart), TableStartRegex);

            var name = string.Empty;
            var stats = new List<KeyValuePair<string, string>>();
            foreach (Match row in RowRegex.Matches(statsTable))
            {
                var cells = row.Groups[1].Value;
                var header = HeaderCellRegex.Match(cells);
                if (header.Success)
                {
                    // The first header is the mob's name; later ones are section titles such as Spawn and Stats.
                    if (name.Length == 0)
                    {
                        name = ToText(header.Groups[1].Value);
                    }
                    continue;
                }

                var cell = DataCellRegex.Match(cells);
                var label = cell.Success ? LabelRegex.Match(cell.Groups[1].Value) : Match.Empty;
                if (!label.Success)
                {
                    continue;
                }

                var key = ToStatKey(ToText(label.Groups[1].Value).TrimEnd(':').Trim());
                var valueHtml = cell.Groups[1].Value.Remove(label.Index, label.Length);
                if (key == "special")
                {
                    stats.Add(new KeyValuePair<string, string>(key, ToListText(valueHtml)));
                    continue;
                }

                stats.Add(new KeyValuePair<string, string>(key, ToText(DdbRegex.Replace(valueHtml, string.Empty))));

                // The Namedmobpage template shows HP_regen beside HP and attack_speed beside attacks
                // per round, in "ddb" spans: "HP: 39 (0)", "Attacks per round: 1 (100%)".
                var extra = DdbRegex.Match(valueHtml);
                var extraText = extra.Success ? RemoveParentheses(ToText(extra.Groups[1].Value)) : string.Empty;
                if (extraText.Length > 0 && key == "HP")
                {
                    stats.Add(new KeyValuePair<string, string>("HP_regen", extraText));
                }
                else if (extraText.Length > 0 && key == "attacks_per_round")
                {
                    stats.Add(new KeyValuePair<string, string>("attack_speed", extraText));
                }
            }

            var sections = ReadListSections(content);
            var wikitext = new StringBuilder("{{Namedmobpage\n");
            AppendField(wikitext, "imagefilename", ReadImageFileName(content));
            AppendField(wikitext, "name", name);
            // Not a Namedmobpage field: the page to link to, which the in-game name does not always lead to
            // ("a faerie dragon" is A_Faerie_Dragon). Older pigparse versions ignore it.
            AppendField(wikitext, "wiki_page", pageName);
            foreach (var stat in stats)
            {
                AppendField(wikitext, stat.Key, stat.Value);
            }
            AppendList(wikitext, "known_loot", ListItems(sections, "Known_Loot", "Unique_Loot", "Common_Loot").Select(ToLootLine));
            AppendList(wikitext, "factions", ListItems(sections, "Factions").Select(ToLinkLine));
            AppendList(wikitext, "opposing_factions", ListItems(sections, "Opposing_Factions").Select(ToLinkLine));
            AppendList(wikitext, "related_quests", ListItems(sections, "Related_Quests").Select(ToLinkLine));
            _ = wikitext.Append("}}\n");
            return wikitext.ToString();
        }

        // Only the pair the template adds: "(62% (83%?))" is 62% (83%?).
        private static string RemoveParentheses(string text)
        {
            return text.StartsWith("(", StringComparison.Ordinal) && text.EndsWith(")", StringComparison.Ordinal)
                ? text.Substring(1, text.Length - 2).Trim()
                : text;
        }

        private static string ToStatKey(string label)
        {
            return StatKeys.TryGetValue(label, out var key) ? key : SpacesRegex.Replace(label, "_").ToLowerInvariant();
        }

        // Loot lines use the {{:Item}} form of the old wikitext: EQTool takes the item name from it
        // for the wiki link and the price lookup, and ignores the rest of the line.
        private static string ToLootLine(string listItem)
        {
            var rarity = RarityRegex.Match(listItem);
            var rarityText = rarity.Success ? " " + ToText(rarity.Groups[1].Value) : string.Empty;
            var html = DdbRegex.Replace(RarityRegex.Replace(listItem, string.Empty), string.Empty);

            foreach (Match link in LinkRegex.Matches(html))
            {
                var title = ArticleTitle(link.Groups[1].Value);
                if (title.Length > 0)
                {
                    return "* {{:" + title + "}}" + rarityText;
                }
            }

            var text = ToText(html);
            return text.Length == 0 ? string.Empty : text + rarityText;
        }

        private static string ToLinkLine(string listItem)
        {
            var text = ToListText(listItem).Replace('\n', ' ');
            return text.Contains("[[") ? "* " + text : text;
        }

        private static IEnumerable<string> ListItems(Dictionary<string, List<string>> sections, params string[] sectionIds)
        {
            return sectionIds.SelectMany(id => sections.TryGetValue(id, out var items) ? items : Enumerable.Empty<string>());
        }

        private static void AppendField(StringBuilder wikitext, string key, string value)
        {
            _ = wikitext.Append("| ").Append(key).Append(" = ").Append(Clean(value)).Append('\n');
        }

        private static void AppendList(StringBuilder wikitext, string key, IEnumerable<string> lines)
        {
            _ = wikitext.Append("| ").Append(key).Append(" = \n");
            foreach (var line in lines.Where(a => a.Length > 0))
            {
                _ = wikitext.Append(Clean(line)).Append('\n');
            }
        }

        // EQTool splits the wikitext on "| " and "^", so values must not contain either.
        private static string Clean(string value)
        {
            return (value ?? string.Empty).Replace("| ", "/ ").Replace("^", string.Empty);
        }

        private static IEnumerable<string> FindDisambiguationTitles(string content, string requestedName, string pageName)
        {
            var names = new[] { requestedName, pageName?.Replace('_', ' ') }
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match link in LinkRegex.Matches(content))
            {
                var title = ArticleTitle(link.Groups[1].Value);
                // An_undead_knight lists An Undead Knight too, which differs only in capitals. A redirect would lead back here.
                var isVersion = names.Any(a => title.StartsWith(a + " (", StringComparison.OrdinalIgnoreCase))
                    || (names.Contains(title, StringComparer.OrdinalIgnoreCase) && !RedirectClassRegex.IsMatch(link.Groups[1].Value));
                if (isVersion && seen.Add(title))
                {
                    yield return title;
                }
            }
        }

        // The title of a link to an ordinary wiki page, or "" for any other link.
        private static string ArticleTitle(string linkAttributes)
        {
            var href = HrefAttributeRegex.Match(linkAttributes);
            var title = TitleAttributeRegex.Match(linkAttributes);
            if (!href.Success || !title.Success)
            {
                return string.Empty;
            }

            var hrefValue = SitePath(href.Groups[1].Value);
            if (!hrefValue.StartsWith("/", StringComparison.Ordinal) || hrefValue.StartsWith("//", StringComparison.Ordinal) || NamespaceHrefRegex.IsMatch(hrefValue))
            {
                return string.Empty;
            }

            // MediaWiki's title for a link to a page nobody has written yet.
            const string missingPage = " (page does not exist)";
            var text = WebUtility.HtmlDecode(title.Groups[1].Value).Trim();
            return text.EndsWith(missingPage, StringComparison.Ordinal) ? text.Substring(0, text.Length - missingPage.Length) : text;
        }

        // Some of the copy's pages link to its other pages by full URL, or by the name of a saved file
        // ("Deadly_Lifetap.html"), instead of by path.
        private static string SitePath(string href)
        {
            if (href.StartsWith(FuncampWikiClient.BaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                return href.Substring(FuncampWikiClient.BaseUrl.Length - 1);
            }
            var file = SavedFileHrefRegex.Match(href);
            return file.Success ? "/" + file.Groups[1].Value : href;
        }

        private static string ReadImageFileName(string content)
        {
            const string prefix = "/File:";
            // The template gives the mob's picture a title. Icons in a note above it have none.
            var images = ImageLinkRegex.Matches(content).Cast<Match>().Select(a => a.Value).ToList();
            var image = images.FirstOrDefault(a => TitleAttributeRegex.IsMatch(a)) ?? images.FirstOrDefault() ?? string.Empty;
            var href = SitePath(HrefAttributeRegex.Match(image).Groups[1].Value);
            return href.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? Uri.UnescapeDataString(WebUtility.HtmlDecode(href.Substring(prefix.Length)))
                : string.Empty;
        }

        // Each section heading's id (such as Known_Loot) mapped to the section's list items.
        private static Dictionary<string, List<string>> ReadListSections(string content)
        {
            var sections = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var headings = HeadingRegex.Matches(content);
            for (var i = 0; i < headings.Count; i++)
            {
                var heading = headings[i];
                var id = IdRegex.Match(heading.Groups[2].Value);
                var key = id.Success ? id.Groups[1].Value : ToText(heading.Groups[2].Value).Replace(' ', '_');
                if (!sections.TryGetValue(key, out var items))
                {
                    items = new List<string>();
                    sections[key] = items;
                }

                var start = heading.Index + heading.Length;
                var end = i + 1 < headings.Count ? headings[i + 1].Index : content.Length;
                ReadListItems(RemoveElements(content.Substring(start, end - start), TooltipStartRegex), items);
            }
            return sections;
        }

        // Every list item, each one followed by the items of the lists inside it, as the wikitext has them.
        private static void ReadListItems(string html, List<string> items)
        {
            for (var listItem = ListItemStartRegex.Match(html); listItem.Success;)
            {
                var element = GetListItemAt(html, listItem.Index);
                items.Add(RemoveElements(element, ListStartRegex));
                var nested = ListStartRegex.Match(element);
                if (nested.Success)
                {
                    ReadListItems(element.Substring(nested.Index), items);
                }
                listItem = ListItemStartRegex.Match(html, listItem.Index + element.Length);
            }
        }

        // The list item that begins at start. Hand-written lists may leave out </li>, so the next item or the
        // end of the list ends it too.
        private static string GetListItemAt(string html, int start)
        {
            var depth = 0;
            for (var tag = ListTagRegex.Match(html, start + 1); tag.Success; tag = tag.NextMatch())
            {
                var closes = tag.Groups[1].Value == "/";
                if (!tag.Groups[2].Value.Equals("li", StringComparison.OrdinalIgnoreCase))
                {
                    depth += closes ? -1 : 1;
                    if (depth < 0)
                    {
                        return html.Substring(start, tag.Index - start);
                    }
                }
                else if (depth == 0)
                {
                    return html.Substring(start, (closes ? tag.Index + tag.Length : tag.Index) - start);
                }
            }
            return html.Substring(start);
        }

        private static string ReadPageName(string html)
        {
            var match = PageNameRegex.Match(html);
            if (!match.Success)
            {
                return string.Empty;
            }
            try
            {
                return JsonSerializer.Deserialize<string>("\"" + match.Groups[1].Value + "\"") ?? string.Empty;
            }
            catch (JsonException)
            {
                return match.Groups[1].Value;
            }
        }

        private static string ReadContent(string html)
        {
            var marker = html.IndexOf("id=\"mw-content-text\"", StringComparison.Ordinal);
            if (marker < 0)
            {
                return html;
            }
            var content = GetElementAt(html, html.LastIndexOf("<div", marker, StringComparison.OrdinalIgnoreCase));
            return content.Length > 0 ? content : html;
        }

        // One line of plain text: links become their text, tags are dropped.
        private static string ToText(string html)
        {
            html = AutonumberLinkRegex.Replace(html, string.Empty);
            html = TagRegex.Replace(BlockTagRegex.Replace(html, " "), string.Empty);
            return SpacesRegex.Replace(WebUtility.HtmlDecode(html), " ").Trim();
        }

        // Text with wiki links: links to wiki pages become [[Title]], block tags become line breaks.
        private static string ToListText(string html)
        {
            html = RemoveElements(html, TooltipStartRegex);
            html = AutonumberLinkRegex.Replace(DdbRegex.Replace(html, string.Empty), string.Empty);
            html = LinkRegex.Replace(html, link =>
            {
                var title = ArticleTitle(link.Groups[1].Value);
                return title.Length > 0 ? "[[" + title + "]]" : link.Groups[2].Value;
            });
            html = TagRegex.Replace(BlockTagRegex.Replace(html, "\n"), string.Empty);
            var lines = WebUtility.HtmlDecode(html)
                .Split('\n')
                .Select(a => SpacesRegex.Replace(a, " ").Trim())
                .Where(a => a.Length > 0);
            return string.Join("\n", lines);
        }

        // The outer HTML of the element whose start tag begins at start, matching nested tags of the same name.
        private static string GetElementAt(string html, int start)
        {
            if (start < 0 || start >= html.Length)
            {
                return string.Empty;
            }

            var tagName = StartTagName.Match(html, start);
            if (!tagName.Success)
            {
                return string.Empty;
            }

            var tags = ElementTagRegexes.GetOrAdd(tagName.Groups[1].Value, name => new Regex("<(/?)" + Regex.Escape(name) + @"\b[^>]*>", Options));
            var depth = 0;
            for (var tag = tags.Match(html, start); tag.Success; tag = tag.NextMatch())
            {
                if (tag.Groups[1].Value == "/")
                {
                    depth--;
                }
                else if (!tag.Value.EndsWith("/>", StringComparison.Ordinal))
                {
                    depth++;
                }

                if (depth <= 0)
                {
                    return html.Substring(start, tag.Index + tag.Length - start);
                }
            }
            return html.Substring(start);
        }

        private static string RemoveElements(string html, Regex startTag)
        {
            var result = new StringBuilder();
            var position = 0;
            while (true)
            {
                var match = startTag.Match(html, position);
                var element = match.Success ? GetElementAt(html, match.Index) : string.Empty;
                if (element.Length == 0)
                {
                    break;
                }
                _ = result.Append(html, position, match.Index - position);
                position = match.Index + element.Length;
            }
            return result.Append(html, position, html.Length - position).ToString();
        }
    }
}

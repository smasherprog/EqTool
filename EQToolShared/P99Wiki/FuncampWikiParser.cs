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
        private static readonly Regex ListItemStartRegex = new Regex(@"<li\b", Options);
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
                page.Wikitext = BuildWikitext(content, table);
                return page;
            }

            page.DisambiguationTitles.AddRange(FindDisambiguationTitles(content, requestedName, page.PageName));
            page.Kind = page.DisambiguationTitles.Count > 0 ? WikiPageKind.Disambiguation : WikiPageKind.Other;
            return page;
        }

        private static string BuildWikitext(string content, string statsTable)
        {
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
                var extraText = extra.Success ? ToText(extra.Groups[1].Value).Trim('(', ')', ' ') : string.Empty;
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

        private static string ToStatKey(string label)
        {
            return StatKeys.TryGetValue(label, out var key) ? key : SpacesRegex.Replace(label, "_").ToLowerInvariant();
        }

        // Loot lines use the {{:Item}} form of the old wikitext: EQTool takes the item name from it
        // for the wiki link and the price lookup, and ignores the rest of the line.
        private static string ToLootLine(string listItem)
        {
            var html = RemoveElements(listItem, TooltipStartRegex);
            var rarity = RarityRegex.Match(html);
            var rarityText = rarity.Success ? " " + ToText(rarity.Groups[1].Value) : string.Empty;
            html = DdbRegex.Replace(RarityRegex.Replace(html, string.Empty), string.Empty);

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
            var prefixes = new[] { requestedName, pageName?.Replace('_', ' ') }
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim() + " (")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match link in LinkRegex.Matches(content))
            {
                var title = ArticleTitle(link.Groups[1].Value);
                if (prefixes.Any(p => title.StartsWith(p, StringComparison.OrdinalIgnoreCase)) && seen.Add(title))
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

            var hrefValue = href.Groups[1].Value;
            if (!hrefValue.StartsWith("/", StringComparison.Ordinal) || hrefValue.StartsWith("//", StringComparison.Ordinal) || NamespaceHrefRegex.IsMatch(hrefValue))
            {
                return string.Empty;
            }
            return WebUtility.HtmlDecode(title.Groups[1].Value).Trim();
        }

        private static string ReadImageFileName(string content)
        {
            const string prefix = "/File:";
            var image = ImageLinkRegex.Match(content);
            var href = image.Success ? HrefAttributeRegex.Match(image.Value) : Match.Empty;
            if (!href.Success || !href.Groups[1].Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }
            return Uri.UnescapeDataString(WebUtility.HtmlDecode(href.Groups[1].Value.Substring(prefix.Length)));
        }

        // Each section heading's id (such as Known_Loot) mapped to the section's top-level list items.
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
                var section = content.Substring(start, end - start);
                var position = 0;
                while (true)
                {
                    var listItem = ListItemStartRegex.Match(section, position);
                    var element = listItem.Success ? GetElementAt(section, listItem.Index) : string.Empty;
                    if (element.Length == 0)
                    {
                        break;
                    }
                    items.Add(element);
                    position = listItem.Index + element.Length;
                }
            }
            return sections;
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

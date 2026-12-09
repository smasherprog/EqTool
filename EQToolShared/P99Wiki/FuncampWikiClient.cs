using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace EQToolShared.P99Wiki
{
    public sealed class WikiLookupResult
    {
        public static readonly WikiLookupResult NotFound = new WikiLookupResult(string.Empty, string.Empty, false);

        public WikiLookupResult(string wikitext, string pageName, bool zoneSpecific)
        {
            Wikitext = wikitext;
            PageName = pageName;
            ZoneSpecific = zoneSpecific;
        }

        /// <summary>Namedmobpage wikitext, or "" when no mob page was found.</summary>
        public string Wikitext { get; }

        public string PageName { get; }

        /// <summary>True when the name led to a disambiguation page and the zone picked the mob page.</summary>
        public bool ZoneSpecific { get; }

        public bool Found => Wikitext.Length > 0;
    }

    /// <summary>
    /// Looks up mob pages on p99.funcamp.net, a static copy of the P99 wiki, and builds its URLs.
    /// wiki.project1999.com itself is behind a Cloudflare human check that blocks automated
    /// requests, its images included.
    /// </summary>
    public sealed class FuncampWikiClient
    {
        public const string BaseUrl = "https://p99.funcamp.net/";

        private static readonly TextInfo TitleCase = new CultureInfo("en-US", false).TextInfo;
        private readonly HttpClient httpClient;

        public FuncampWikiClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        /// <summary>
        /// Finds the mob page for an NPC name. When the name leads to a disambiguation page, the zone
        /// (a short zone name such as "crushbone") picks one of the pages it links to.
        /// Throws HttpRequestException for errors other than a missing page.
        /// </summary>
        public async Task<WikiLookupResult> LookupAsync(string name, string zone, CancellationToken cancellationToken = default)
        {
            var pageName = MapSpecialNames(name, zone);
            var page = await GetPageAsync(pageName, cancellationToken).ConfigureAwait(false);
            if (page == null)
            {
                // A few pages exist only in Title Case, with no redirect from the in-game name:
                // "a faerie dragon" is A_Faerie_Dragon, "DeGarran Kixl" is Degarran_Kixl.
                var titleCase = TitleCase.ToTitleCase(pageName);
                if (ToPageTitle(titleCase) != ToPageTitle(pageName))
                {
                    page = await GetPageAsync(titleCase, cancellationToken).ConfigureAwait(false);
                }
                if (page == null)
                {
                    return WikiLookupResult.NotFound;
                }
            }
            if (page.Kind == WikiPageKind.Mob)
            {
                return new WikiLookupResult(page.Wikitext, page.PageName, false);
            }
            if (page.Kind != WikiPageKind.Disambiguation)
            {
                return WikiLookupResult.NotFound;
            }

            var chosen = WikiDisambiguation.Choose(page.DisambiguationTitles, zone);
            if (string.IsNullOrWhiteSpace(chosen))
            {
                return WikiLookupResult.NotFound;
            }
            var target = await GetPageAsync(chosen, cancellationToken).ConfigureAwait(false);
            return target?.Kind == WikiPageKind.Mob
                ? new WikiLookupResult(target.Wikitext, target.PageName, true)
                : WikiLookupResult.NotFound;
        }

        /// <summary>Fetches and parses one page. Returns null when the page does not exist.</summary>
        public async Task<WikiPage> GetPageAsync(string name, CancellationToken cancellationToken = default)
        {
            using (var response = await httpClient.GetAsync(ToUrl(name), cancellationToken).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }
                _ = response.EnsureSuccessStatusCode();
                var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                return FuncampWikiParser.Parse(html, name.Replace('_', ' ').Trim());
            }
        }

        /// <summary>
        /// The site's page title for a name. Titles are case-sensitive and, as in MediaWiki, always
        /// start with a capital letter: "a large rat" is A_large_rat. The site serves wiki redirects
        /// itself, so A_large_rat returns the A_Large_Rat page.
        /// </summary>
        public static string ToPageTitle(string name)
        {
            var title = (name ?? string.Empty).Trim().Replace(' ', '_');
            return title.Length == 0 ? title : char.ToUpperInvariant(title[0]) + title.Substring(1);
        }

        /// <summary>The page's URL, for requests and for links people open.</summary>
        public static string ToUrl(string name)
        {
            return BaseUrl + Escape(ToPageTitle(name));
        }

        /// <summary>The URL of an image, from a file name such as Npc_fippy_darkpaw.png.</summary>
        public static string ToImageUrl(string fileName)
        {
            return BaseUrl + "images/" + Escape((fileName ?? string.Empty).Trim().Replace(' ', '_'));
        }

        // Percent-encodes a title the way the site's own links do (MediaWiki's wfUrlencode), which
        // leaves these characters as they are: "Spell:_Lull", "Orc_Legionnaire_(Crushbone)".
        private static readonly string[] KeptCharacters = { ";", "@", "$", "!", "*", "(", ")", ",", "/", "~", ":" };

        private static string Escape(string title)
        {
            var escaped = Uri.EscapeDataString(title);
            foreach (var kept in KeptCharacters)
            {
                escaped = escaped.Replace(Uri.EscapeDataString(kept), kept, StringComparison.Ordinal);
            }
            return escaped;
        }

        /// <summary>Names whose plain wiki page is not the mob's page.</summary>
        public static string MapSpecialNames(string name, string zone)
        {
            name = (name ?? string.Empty).Replace('_', ' ').Trim();
            if (name == "Snitch" && zone == "mischiefplane")
            {
                return "Snitch (PoM)";
            }
            if (name == "Cazic Thule" || name == "Innoruuk" || name == "Bristlebane")
            {
                return name + " (God)";
            }
            return name;
        }
    }

    public static class WikiDisambiguation
    {
        /// <summary>
        /// Picks the page for a zone from titles such as "Orc Legionnaire (Crushbone)": first one whose
        /// parenthesized part names the zone, otherwise the first one that names no zone at all.
        /// The same rules as the wikitext version in WikiApi.Disambig.
        /// </summary>
        public static string Choose(IEnumerable<string> titles, string zone)
        {
            var data = new List<(string Name, string ZonePart)>();
            foreach (var title in titles ?? Enumerable.Empty<string>())
            {
                var name = title?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var zonePart = name;
                var open = name.IndexOf('(');
                if (open != -1)
                {
                    var rest = name.Substring(open + 1);
                    var close = rest.IndexOf(')');
                    if (close != -1)
                    {
                        zonePart = rest.Substring(0, close);
                    }
                }
                data.Add((name, zonePart));
            }

            zone = zone?.ToLower() ?? string.Empty;
            var zoneNameMapper = Zones.ZoneNameMapper.FirstOrDefault(a => a.Value == zone);
            foreach (var item in data)
            {
                if (item.ZonePart.Contains(zone))
                {
                    return item.Name;
                }
                if (!string.IsNullOrWhiteSpace(zoneNameMapper.Key) && item.ZonePart.ToLower().Contains(zoneNameMapper.Key))
                {
                    return item.Name;
                }
            }

            data = data.Where(a => !Zones.ZoneNames.Any(b => a.ZonePart.ToLower().Contains(b))).ToList();
            data = data.Where(a => !Zones.ZoneWhoMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            data = data.Where(a => !Zones.ZoneNameMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            return data.FirstOrDefault().Name;
        }
    }
}

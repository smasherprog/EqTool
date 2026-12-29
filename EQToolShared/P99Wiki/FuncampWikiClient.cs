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

        // Mobs whose page has other capitals than both the in-game name and Title Case, or an apostrophe
        // where the game has a backtick. Found by comparing MasterNPCList with the links on the wiki's zone pages.
        private static readonly Dictionary<string, string> WikiSpellings = new[]
        {
            "A burynai excavator", "A burynai slave", "A Chetari dustshaper", "A Chetari runemage", "A Chetari seeker",
            "A fallen iksar", "A kejek tiger", "A kejekan awrat", "A kejekan ispusar", "A klaknak warrior",
            "A Kromzek sorcerer", "A Kunark rhino", "A pickclaw guard", "A pickclaw warrior", "A Ry`Gorr oracle",
            "A sarnak adherent", "A sarnak aruspex", "A sarnak avenger", "A sarnak partisan", "A sarnak scavenger",
            "A sarnak slavedriver", "A Skulking runtling", "A storm giant warlord", "A temple guardian",
            "A tentacle terror", "A very unpleasant hand", "A wandering spirit", "An iksar anchorite",
            "An iksar brigand", "An iksar knight", "An iksar outcast", "An iksar picaroon", "An iksar slave",
            "An imperial Escort", "Avatar of Dread", "Bob the Painter", "Captains skiff", "Chancellor of Di`Zok",
            "Estrella of Gloomwater", "Gaxl the Scribe", "IceFang", "Iron guardian", "Sergeant C`orm",
            "A kerran ademzada shaman", "A kerran ghazi", "A kerran puzhal", "Advisor Sh'Orok", "Draxiz N'Ryt",
            "Garzicor's Corpse", "Garzicor's Wraith", "Granin O'Gill", "Guard S'Lon", "Lizza D'Unnar",
            "Nilit's contraption", "Rosch Val L'Vlor", "Velketor's Experiment", "Maligar's Enraged Doppleganger",
            "Ry'Gorr Messenger",
        }.ToDictionary(SpellingKey, StringComparer.OrdinalIgnoreCase);

        private static string SpellingKey(string name)
        {
            return name.Replace('\'', '`');
        }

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
                if (page == null && WikiSpellings.TryGetValue(SpellingKey(pageName), out var spelling))
                {
                    page = await GetPageAsync(spelling, cancellationToken).ConfigureAwait(false);
                }
                if (page == null)
                {
                    return WikiLookupResult.NotFound;
                }
            }
            if (page.Kind == WikiPageKind.Mob)
            {
                // Which Snitch it is depends on the zone, so one zone's page must not be cached for all.
                return new WikiLookupResult(page.Wikitext, page.PageName, MapSpecialNames(name, null) == "Snitch");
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
        // What the wiki puts in parentheses that Zones does not know as a zone's name, and the zones whose
        // wiki pages list those mobs. The orcs around Crushbone are Crushbone orcs, not Deathfist ones.
        private static readonly Dictionary<string, string[]> WikiZoneNames = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Beholder's Maze"] = new[] { "beholder" },
            ["Butcherblock"] = new[] { "butcher" },
            ["CC"] = new[] { "crystal" },
            ["Crushbone"] = new[] { "crushbone", "butcher", "gfaydark", "lfaydark" },
            ["Eastern Karana"] = new[] { "eastkarana" },
            ["HK"] = new[] { "highkeep" },
            ["Iksar"] = new[] { "fieldofbone", "kurn", "lakeofillomen", "swampofnohope", "warslikswood" },
            ["Kerra Island"] = new[] { "kerraridge" },
            ["Kunark"] = new[] { "lakeofillomen", "warslikswood" },
            ["Lake Rathe"] = new[] { "lakerathe" },
            ["LOIO"] = new[] { "lakeofillomen" },
            ["North Felwithe"] = new[] { "felwithea" },
            ["PoM"] = new[] { "mischiefplane" },
            ["Qeynos Aqueducts"] = new[] { "qcat" },
            ["South Felwithe"] = new[] { "felwitheb" },
            ["TOFS"] = new[] { "frozenshadow" },
            ["Toxxulia"] = new[] { "tox" },
            ["Western Karana"] = new[] { "qey2hh1" },
            ["WL"] = new[] { "wakening" },
        };
        /// <summary>
        /// Picks the page for a zone from titles such as "Orc Legionnaire (Crushbone)": first one whose
        /// parenthesized part names the zone, otherwise the first one that names no zone at all.
        /// Without a zone, the first one.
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
            // Exact zone first: "Lower Guk" is gukbottom, and "Upper Guk" must not match just any "Guk".
            var exact = data.FirstOrDefault(a => zone.Length > 0 && Zones.TranslateToMapName(a.ZonePart) == zone).Name
                ?? data.FirstOrDefault(a => WikiZoneNames.TryGetValue(a.ZonePart, out var zones) && zones.Contains(zone)).Name;
            if (exact != null)
            {
                return exact;
            }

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

            data = data.Where(a => !WikiZoneNames.ContainsKey(a.ZonePart)).ToList();
            data = data.Where(a => !Zones.ZoneNames.Any(b => a.ZonePart.ToLower().Contains(b))).ToList();
            data = data.Where(a => !Zones.ZoneWhoMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            data = data.Where(a => !Zones.ZoneNameMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            return data.FirstOrDefault().Name;
        }
    }
}

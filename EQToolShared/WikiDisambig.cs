using System.Collections.Generic;
using System.Linq;

namespace EQToolShared
{
    // The wiki has a page listing the versions of a mob that share a name, one line each:
    // "{{Disambig3|[[Orc Legionnaire (Crushbone)]] (Faydwer Version)}}"
    public static class WikiDisambig
    {
        private class Version
        {
            public string Name { get; set; }
            public string ZonePart { get; set; }
        }

        // The page to use for the given zone: the version from that zone, or else the first one that
        // doesn't name a zone. Null when there is neither.
        public static string FindPage(string response, string zone)
        {
            var splits = response.Split('\n').Select(a => a.Trim()).Where(a => a.Contains("Disambig")).ToList();
            var data = new List<Version>();
            foreach (var item in splits)
            {
                var r = new Version();
                var indexof = item.IndexOf("[[");
                if (indexof == -1)
                {
                    continue;
                }
                var name = item.Substring(indexof + 2);
                indexof = name.IndexOf("]]");
                if (indexof == -1)
                {
                    continue;
                }
                name = name.Substring(0, indexof);
                r.Name = name.Trim();
                r.ZonePart = r.Name;
                data.Add(r);
                indexof = name.IndexOf("(");
                if (indexof == -1)
                {
                    continue;
                }
                var zonefromdata = name.Substring(indexof + 1);
                indexof = zonefromdata.IndexOf(")");
                if (indexof == -1)
                {
                    continue;
                }
                r.ZonePart = zonefromdata.Substring(0, indexof);
            }
            zone = zone?.ToLower() ?? string.Empty;
            var zonnamemapper = Zones.ZoneNameMapper.FirstOrDefault(a => a.Value == zone);

            foreach (var item in data)
            {
                if (item.ZonePart.Contains(zone))
                {
                    return item.Name;
                }
                else if (!string.IsNullOrWhiteSpace(zonnamemapper.Key) && item.ZonePart.ToLower().Contains(zonnamemapper.Key))
                {
                    return item.Name;
                }
            }

            data = data.Where(a => !Zones.ZoneNames.Any(b => a.ZonePart.ToLower().Contains(b))).ToList();
            data = data.Where(a => !Zones.ZoneWhoMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            data = data.Where(a => !Zones.ZoneNameMapper.Keys.Any(b => a.ZonePart.ToLower().Contains(b.ToLower()))).ToList();
            return data.FirstOrDefault()?.Name;
        }
    }
}

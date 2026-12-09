using EQToolApis.DB;
using EQToolApis.DB.Models;
using EQToolShared;
using EQToolShared.P99Wiki;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace EQToolApis.Services
{
    /// <summary>
    /// Serves P99 wiki mob pages to EQTool as Namedmobpage wikitext. wiki.project1999.com is behind a
    /// Cloudflare human check, so pages come from its static copy at p99.funcamp.net, converted to the
    /// same wikitext, and are cached in P99WikiByNames.
    /// </summary>
    public class P99WikiApi
    {
        private static readonly HttpClient httpclient = CreateHttpClient();
        private static readonly FuncampWikiClient wikiClient = new(httpclient);

        // Names with no mob page, remembered for a while so repeated lookups do not go to the site each time.
        private static readonly ConcurrentDictionary<string, DateTime> misses = new(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan missLifetime = TimeSpan.FromHours(6);

        private readonly EQToolContext toolContext;

        public P99WikiApi(EQToolContext toolContext)
        {
            this.toolContext = toolContext;
        }

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.Add("User-Agent", "request");
            return client;
        }

        public async Task<string> GetDataAsync(string? name, string? zone)
        {
            name = name?.Trim() ?? string.Empty;
            zone = string.IsNullOrWhiteSpace(zone) ? null : zone.Trim();
            if (zone != null && !Zones.ZoneNames.Any(b => string.Equals(b, zone, StringComparison.OrdinalIgnoreCase)))
            {
                return string.Empty;
            }

            var cleanname = name.Replace('_', ' ');
            if (!MasterNPCList.NPCs.Contains(cleanname) && !MasterItemList.ItemsFastLoopup.Contains(cleanname))
            {
                return string.Empty;
            }

            // Rows for names that led to a disambiguation page are stored per zone ("" when there was no zone).
            var zoneKey = zone ?? string.Empty;
            var cached = await toolContext.P99WikiByNames.FirstOrDefaultAsync(a => a.Name == cleanname && (a.ZoneName == null || a.ZoneName == zoneKey));
            if (cached != null && IsMobPage(cached.Data))
            {
                return cached.Data;
            }

            var missKey = cleanname + "|" + zoneKey;
            if (misses.TryGetValue(missKey, out var until) && until > DateTime.UtcNow)
            {
                return string.Empty;
            }

            WikiLookupResult result;
            try
            {
                result = await wikiClient.LookupAsync(cleanname, zone);
            }
            catch (Exception)
            {
                // Network trouble or an error page: not remembered as a miss, so the next lookup tries again.
                return string.Empty;
            }

            if (!result.Found)
            {
                misses[missKey] = DateTime.UtcNow.Add(missLifetime);
                return string.Empty;
            }

            var rowZone = result.ZoneSpecific ? zoneKey : null;
            if (cached != null)
            {
                cached.Data = result.Wikitext;
                cached.ZoneName = rowZone;
            }
            else
            {
                _ = toolContext.Add(new P99WikiByName
                {
                    Name = cleanname,
                    ZoneName = rowZone,
                    Data = result.Wikitext
                });
            }
            _ = await toolContext.SaveChangesAsync();
            return result.Wikitext;
        }

        // Rows cached from wiki.project1999.com can hold disambiguation or other pages, which the mob window cannot show.
        private static bool IsMobPage(string? data)
        {
            return !string.IsNullOrEmpty(data) && data.Contains("| name", StringComparison.Ordinal);
        }
    }
}

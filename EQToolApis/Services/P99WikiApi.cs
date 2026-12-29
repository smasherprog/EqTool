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
    /// same wikitext, and are cached in P99WikiByNames for a month. The next lookup after that fetches the
    /// page again. If that brings no good page, the cached one is kept, and tried again a day later.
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
            if (cached != null && cached.ExpiresAtUtc > DateTime.UtcNow)
            {
                return cached.Data;
            }

            var missKey = cleanname + "|" + zoneKey;
            if (cached == null && misses.TryGetValue(missKey, out var until) && until > DateTime.UtcNow)
            {
                return string.Empty;
            }

            WikiLookupResult? result = null;
            try
            {
                result = await wikiClient.LookupAsync(cleanname, zone);
            }
            catch (Exception)
            {
                // Network trouble or an error page: not remembered as a miss, so the next lookup tries again.
            }

            var oldData = cached?.Data ?? string.Empty;
            if (result == null || !result.Found || !FuncampWikiParser.IsGoodReplacement(oldData, result.Wikitext))
            {
                if (cached != null)
                {
                    cached.ExpiresAtUtc = DateTime.UtcNow.AddDays(1);
                    _ = await toolContext.SaveChangesAsync();
                }
                else if (result != null)
                {
                    misses[missKey] = DateTime.UtcNow.Add(missLifetime);
                }
                return oldData;
            }

            if (cached == null)
            {
                cached = new P99WikiByName { Name = cleanname };
                _ = toolContext.Add(cached);
            }
            cached.ZoneName = result.ZoneSpecific ? zoneKey : null;
            cached.Data = FuncampWikiParser.KeepUnshownStats(oldData, result.Wikitext);
            cached.ExpiresAtUtc = DateTime.UtcNow.AddMonths(1);
            _ = await toolContext.SaveChangesAsync();
            return cached.Data;
        }
    }
}

using EQToolApis.DB;
using EQToolApis.DB.Models;
using EQToolApis.Hubs;
using EQToolApis.Models;
using EQToolShared.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace EQToolApis.Pages
{
    public class IndexModel : PageModel
    {
        public readonly DBData AllData;
        public readonly NoteableNPCCache noteableNPCCache;
        public List<List<TODModel>> NoteableNPCs =
        [
            [],
            []
        ];
        public ServerMessage ServerMessage { get; set; } = new ServerMessage();
        public List<QuakeCache> Quakes = [];
        // One card per supported server (see SupportedServers), indexed by the Servers value.
        public static readonly PigParseStats[] PigParseStats =
        [
            new(){ Server = Servers.Green, CssClass = "success"},
            new(){ Server = Servers.Blue , CssClass = "primary"},
        ];
        private static DateTime LastPigParseStat = DateTime.UtcNow.AddMinutes(-10);

        public string? DiscordUsername { get; private set; }
        public string? DiscordAvatar { get; private set; }
        public IndexModel(DBData allData, EQToolContext eQToolContext, NoteableNPCCache noteableNPCCache)
        {
            this.noteableNPCCache = noteableNPCCache;
            AllData = allData;
            if ((DateTime.UtcNow - LastPigParseStat).TotalSeconds > 20)
            {
                lock (PigParseStats)
                {
                    if ((DateTime.UtcNow - LastPigParseStat).TotalSeconds > 20)
                    {
                        LastPigParseStat = DateTime.UtcNow;
                        var connections = PPHub.connections.ToArray();
                        var lasthour = DateTime.UtcNow.AddHours(-1);
                        foreach (var stat in PigParseStats)
                        {
                            var server = stat.Server;
                            stat.PigParsePlayerCount = connections.Count(a => a.Value.Server == server);
                            stat.zoneStats = connections
                                .Select(a => a.Value)
                                .Where(a => a.Server == server)
                                .GroupBy(a => a.Zone)
                                .Select(a => new PigParseZoneStat { Zone = a.Key, Count = a.Count() })
                                .Where(a => a.Zone is not "fearplane" and not "hateplane" and not "sleeper")
                                .ToList();
                            stat.PigParseUniquePlayerCount = eQToolContext.EqToolExceptions.Where(a => a.Server == server && a.DateCreated > lasthour).Select(a => a.IpAddress).Distinct().Count();
                        }
                    }
                }
            }

            ServerMessage = eQToolContext.ServerMessages.FirstOrDefault();
            var keyname = new List<KeyValuePair<string, string>>()
            {
                new("westwastes", "Scout Charisa"),
                new("westwastes", "a Kromzek Captain")
            };
            Quakes = eQToolContext.QuakeTimes.OrderByDescending(a => a.DateTime).Take(10).Select(a => new QuakeCache { DateTime = a.DateTime, Server = a.Server }).ToList(); ;
            for (var server = 0; server < NoteableNPCs.Count; server++)
            {
                foreach (var item in keyname)
                {
                    var def = new TODModel
                    {
                        FixedTimeNPCDateTimes = [],
                        RangeTimeNPCDateTime = [],
                        Name = item.Value
                    };
                    NoteableNPCs[server].Add(def);
                    if (noteableNPCCache.ServerData[server].Zones.TryGetValue(item.Key, out var npc))
                    {
                        var n = npc.FirstOrDefault(a => a.Name == item.Value);
                        if (n != null)
                        {
                            def.EventTime = n.LastDeath ?? n.LastSeen ?? null;
                            if (n.Name == "Scout Charisa" && def.EventTime.HasValue)
                            {
                                for (var i = 1; i <= 5; i++)
                                {
                                    def.FixedTimeNPCDateTimes.Add(def.EventTime.Value.AddHours(10 * i));
                                }
                            }
                            else if (n.Name == "a Kromzek Captain" && def.EventTime.HasValue)
                            {
                                for (var i = 1; i <= 5; i++)
                                {
                                    def.FixedTimeNPCDateTimes.Add(def.EventTime.Value.AddHours(10 * i));
                                }
                            }
                        }
                    }
                }
            }

        }


        public async Task<IActionResult> OnGetAsync()
        {
            var result = await HttpContext.AuthenticateAsync("DiscordCookie");
            if (result.Succeeded && result.Principal != null)
            {
                DiscordUsername = result.Principal.FindFirst(ClaimTypes.Name)?.Value;
                DiscordAvatar = result.Principal.FindFirst("urn:discord:avatar")?.Value;
            }
            return Page();
        }
    }
}

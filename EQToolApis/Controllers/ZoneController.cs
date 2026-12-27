using EQToolApis.DB;
using EQToolApis.Hubs;
using EQToolApis.Models;
using EQToolApis.Services;
using EQToolShared;
using EQToolShared.APIModels.ZoneControllerModels;
using EQToolShared.Enums;
using EQToolShared.HubModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace EQToolApis.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("api/zone")]
    public class ZoneController : ControllerBase
    {
        private readonly EQToolContext dbcontext;
        private readonly NpcTrackingService notableNpcService;
        private readonly IHubContext<PPHub> ppHubContext;
        private static readonly Dictionary<(Servers Server, string Timer), DateTime> LastKaelSend = [];
        private static readonly QuakeCache[] QuakeCache = new QuakeCache[(int)Servers.MaxServers]
        {
            new() { Server = Servers.Green, DateTime = DateTimeOffset.MinValue },
            new() { Server = Servers.Blue, DateTime = DateTimeOffset.MinValue },
            new() { Server = Servers.Red, DateTime = DateTimeOffset.MinValue },
            new() { Server = Servers.Quarm, DateTime = DateTimeOffset.MinValue }
        };

        public ZoneController(EQToolContext dbcontext, NpcTrackingService notableNpcService, IHubContext<PPHub> ppHubContext)
        {
            this.ppHubContext = ppHubContext;
            this.dbcontext = dbcontext;
            this.notableNpcService = notableNpcService;
        }

        [Route("npcactivity"), HttpPost]
        public async Task SeenAsync([FromBody] NPCActivityRequest model)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (string.IsNullOrWhiteSpace(ip) || dbcontext.IPBans.Any(a => a.IpAddress == ip))
            {
                return;
            }
            if (Zones.KaelFactionMobs.Contains(model.NPCData.Name))
            {
                if (model.IsDeath)
                {
                    await SendKaelTimerAsync(model.Server, "Next Kael Faction Pull", durationInSeconds: 28 * 60, cooldownInSeconds: 10);
                }
                if (model.IsEngaged)
                {
                    await SendKaelTimerAsync(model.Server, "Kael Faction Pull In Progress", durationInSeconds: 90, cooldownInSeconds: 30);
                }
            }
            notableNpcService.Add(model, ip);
        }

        // Everyone at the pull reports it, so each server is only sent a timer once per cooldown.
        private async Task SendKaelTimerAsync(Servers server, string name, int durationInSeconds, int cooldownInSeconds)
        {
            lock (LastKaelSend)
            {
                if (LastKaelSend.TryGetValue((server, name), out var last) && (DateTime.UtcNow - last).TotalSeconds <= cooldownInSeconds)
                {
                    return;
                }
                LastKaelSend[(server, name)] = DateTime.UtcNow;
            }

            await ppHubContext.Clients.Group(server.ToString()).SendAsync("AddCustomTrigger", new SignalrCustomTimer
            {
                Server = server,
                DurationInSeconds = durationInSeconds,
                Name = name
            });
        }

        [Route("quakev2/{server}"), HttpGet]
        public void Quake(Servers server)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (string.IsNullOrWhiteSpace(ip) || dbcontext.IPBans.Any(a => a.IpAddress == ip))
            {
                return;
            }
            var d = DateTimeOffset.UtcNow.AddHours(-2);
            lock (QuakeCache)
            {
                if (QuakeCache[(int)server].DateTime < d)
                {
                    QuakeCache[(int)server].DateTime = DateTimeOffset.Now;
                    if (!dbcontext.QuakeTimes.Any(a => a.DateTime > d && a.Server == server))
                    {
                        _ = dbcontext.QuakeTimes.Add(new DB.Models.QuakeTime { DateTime = DateTimeOffset.UtcNow, Server = server });
                        _ = dbcontext.SaveChanges();
                    }
                }
            }
        }
    }
}
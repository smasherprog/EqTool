using EQToolApis.DB;
using EQToolApis.DB.Models;
using EQToolShared;
using EQToolShared.APIModels.BoatControllerModels;
using EQToolShared.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace EQToolApis.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("api/boat")]
    public class BoatController : ControllerBase
    {
        private readonly EQToolContext dbcontext;
        private readonly IMemoryCache memoryCache;

        public BoatController(EQToolContext dbcontext, IMemoryCache memoryCache)
        {
            this.dbcontext = dbcontext;
            this.memoryCache = memoryCache;
        }

        [Route("seen"), HttpPost]
        public void SeenAsync([FromBody] BoatActivityRequest model)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (string.IsNullOrWhiteSpace(ip) || dbcontext.IPBans.Any(a => a.IpAddress == ip))
            {
                return;
            }
            var zones = Zones.Boats.Select(a => a.StartPoint).ToList();
            if (!zones.Contains(model.StartPoint))
            {
                return;
            }
            var mintime = DateTimeOffset.Now.AddMinutes(-1);
            if (!this.dbcontext.EQBoatActivites.Any(a => a.Zone == model.StartPoint && a.Boat == model.Boat && a.Server == model.Server && a.LastSeen > mintime))
            {
                this.dbcontext.Add(new EQBoatActivity
                {
                    Zone = model.StartPoint,
                    LastSeen = DateTimeOffset.Now,
                    Server = model.Server,
                    Boat = model.Boat
                });
                this.dbcontext.SaveChanges();
            }
        }

        [Route("serverActivity/{server}"), HttpGet]
        public List<BoatActivityResponce> serverActivity(Servers server)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (string.IsNullOrWhiteSpace(ip) || dbcontext.IPBans.Any(a => a.IpAddress == ip))
            {
                return new List<BoatActivityResponce>();
            }

            // every open pigparse asks for this every few minutes
            return memoryCache.GetOrCreate($"boats {server}", a =>
            {
                a.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
                return GetNewestSightings(server);
            }) ?? new List<BoatActivityResponce>();
        }

        // One small query per boat: a single GroupBy query makes SQL Server read every sighting on the server.
        private List<BoatActivityResponce> GetNewestSightings(Servers server)
        {
            var sightings = new List<BoatActivityResponce>();
            foreach (var boat in Enum.GetValues<Boats>())
            {
                var newest = dbcontext.EQBoatActivites
                    .Where(a => a.Server == server && a.Boat == boat)
                    .OrderByDescending(a => a.EQBoatActivityId)
                    .Select(a => new BoatActivityResponce
                    {
                        Boat = a.Boat,
                        StartPoint = a.Zone,
                        LastSeen = a.LastSeen
                    }).FirstOrDefault();
                if (newest != null)
                {
                    sightings.Add(newest);
                }
            }
            return sightings;
        }
    }
}
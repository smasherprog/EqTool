using EQToolApis.Models;
using EQToolShared.Enums;
using EQToolShared.HubModels;
using EQToolShared.Map;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace EQToolApis.Hubs
{
    // Relays map locations, dragon roars and tombstones for the supported servers only (see
    // SupportedServers); anything for Red or Quarm is ignored.
    public class PPHub : Hub
    {
        public static readonly ConcurrentDictionary<string, SignalrPlayerV2> connections = new ConcurrentDictionary<string, SignalrPlayerV2>();
        // Kept so players who enter the zone after a death still see the tombstone.
        public static readonly ConcurrentDictionary<Guid, SignalrTombstone> tombstones = new ConcurrentDictionary<Guid, SignalrTombstone>();
        // Each tombstone is held for two hours; this only stops a misbehaving client from growing the list without bound.
        private const int MaxTombstones = 10000;

        public async Task PlayerLocationEvent(SignalrPlayerV2 playerLocation)
        {
            if (playerLocation == null)
            {
                return;
            }
            if (!SupportedServers.IsSupported(playerLocation.Server))
            {
                // A player who switched to a Red or Quarm character leaves the zone they were shown in.
                await RemoveConnectionAsync();
                return;
            }
            if (connections.TryGetValue(Context.ConnectionId, out var player))
            {
                if (player.GroupName != playerLocation.GroupName)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, player.GroupName);
                    // Take the player off the maps of the zone they left.
                    await Clients.Group(player.GroupName).SendAsync("PlayerDisconnected", player);
                    await Groups.AddToGroupAsync(Context.ConnectionId, playerLocation.GroupName);
                    player.Name = playerLocation.Name;
                    player.GuildName = playerLocation.GuildName;
                    player.Server = playerLocation.Server;
                    player.Zone = playerLocation.Zone;
                    player.Sharing = playerLocation.Sharing;
                    player.TrackingDistance = playerLocation.TrackingDistance;
                    await SendTombstonesToCaller(playerLocation.GroupName);
                }
            }
            else if (connections.TryAdd(Context.ConnectionId, playerLocation))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, playerLocation.GroupName);
                await SendTombstonesToCaller(playerLocation.GroupName);
                Debug.WriteLine($"{playerLocation.GroupName}, TryAdd {playerLocation.Name}, {playerLocation.Zone}");
            }

            await Clients.Group(playerLocation.GroupName).SendAsync("PlayerLocationEvent", playerLocation);
            Debug.WriteLine($"{playerLocation.GroupName}, {playerLocation.Name}, {playerLocation.Zone}, {playerLocation.X}, {playerLocation.Y}, {playerLocation.Z}");
        }
         
        public async Task JoinServerGroup(Servers servers)
        {
            if (!SupportedServers.IsSupported(servers))
            {
                return;
            }
            await Groups.AddToGroupAsync(Context.ConnectionId, servers.ToString());
        }

        public async Task DragonRoarEvent(SignalRDragonRoar dragonRoar)
        {
            if (dragonRoar == null || !SupportedServers.IsSupported(dragonRoar.Server))
            {
                return;
            }
            await Clients.Group(dragonRoar.GroupName).SendAsync("DragonRoarEvent", dragonRoar);
        }

        public async Task TombstoneAddedEvent(SignalrTombstone tombstone)
        {
            var now = DateTime.UtcNow;
            RemoveExpiredTombstones(now);
            if (tombstone == null || !SupportedServers.IsSupported(tombstone.Server) || tombstone.Id == Guid.Empty || string.IsNullOrWhiteSpace(tombstone.Zone) || tombstone.IsExpired(now) || tombstones.Count >= MaxTombstones)
            {
                return;
            }
            tombstones[tombstone.Id] = tombstone;
            await Clients.Group(tombstone.GroupName).SendAsync("TombstoneAddedEvent", tombstone);
        }

        // Sent when a player is resurrected. Without an Id (the player's EQTool restarted since the death),
        // the newest tombstone held for that player on that server is cleared.
        public async Task TombstoneRemovedEvent(SignalrTombstone tombstone)
        {
            if (tombstone == null || !SupportedServers.IsSupported(tombstone.Server))
            {
                return;
            }

            SignalrTombstone? removed = null;
            if (tombstone.Id != Guid.Empty)
            {
                // Still tell the zone when the server no longer holds it, for example after a restart.
                removed = tombstones.TryRemove(tombstone.Id, out var stored) ? stored : tombstone;
            }
            else if (!string.IsNullOrWhiteSpace(tombstone.Name))
            {
                var newest = tombstones.Values
                    .Where(a => a.Server == tombstone.Server && a.Name == tombstone.Name)
                    .OrderByDescending(a => a.TimeOfDeathUtc)
                    .FirstOrDefault();
                if (newest != null && tombstones.TryRemove(newest.Id, out var stored))
                {
                    removed = stored;
                }
            }

            if (removed != null && !string.IsNullOrWhiteSpace(removed.Zone))
            {
                await Clients.Group(removed.GroupName).SendAsync("TombstoneRemovedEvent", removed);
            }
        }

        private async Task SendTombstonesToCaller(string groupName)
        {
            var now = DateTime.UtcNow;
            RemoveExpiredTombstones(now);
            foreach (var tombstone in tombstones.Values.Where(a => a.GroupName == groupName))
            {
                await Clients.Caller.SendAsync("TombstoneAddedEvent", tombstone);
            }
        }

        private static void RemoveExpiredTombstones(DateTime utcNow)
        {
            foreach (var tombstone in tombstones.Values.Where(a => a.IsExpired(utcNow)))
            {
                _ = tombstones.TryRemove(tombstone.Id, out _);
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await RemoveConnectionAsync();
            _ = base.OnDisconnectedAsync(exception);
        }

        // Drops this connection's player from its server and zone groups and tells the zone it left.
        private async Task RemoveConnectionAsync()
        {
            if (connections.TryRemove(Context.ConnectionId, out var player))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, player.Server.ToString());
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, player.GroupName);
                await Clients.Group(player.GroupName).SendAsync("PlayerDisconnected", player);
                Debug.WriteLine($"{player.GroupName}, ReceivePlayerLeftZone {player.Name}, {player.Zone}");
            }
        }
    }
}

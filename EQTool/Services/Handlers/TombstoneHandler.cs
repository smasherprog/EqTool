using EQTool.Models;
using EQToolShared;
using EQToolShared.HubModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;

namespace EQTool.Services.Handlers
{
    // Keeps the tombstones shown on the map: one is made where the player dies and shared with the other
    // EQTool users in that zone, and others arrive from them. A tombstone goes away after
    // SignalrTombstone.Lifetime, when the user deletes it from their own map, or when its owner is
    // resurrected, which also clears it from everyone else's map.
    // Remote tombstones arrive on SignalR threads, so the collections are only touched under the lock.
    public class TombstoneHandler : BaseHandler
    {
        private readonly object storeLock = new object();
        private readonly Dictionary<Guid, SignalrTombstone> tombstones = new Dictionary<Guid, SignalrTombstone>();
        // Tombstones the user deleted, kept until they would have expired so the server cannot send them back.
        private readonly Dictionary<Guid, DateTime> deleted = new Dictionary<Guid, DateTime>();

        private Point3D? lastLocation;
        private string lastLocationZone;

        public event EventHandler<SignalrTombstone> TombstoneAdded;
        public event EventHandler<SignalrTombstone> TombstoneRemoved;

        public TombstoneHandler(BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            logEvents.PlayerLocationEvent += LogEvents_PlayerLocationEvent;
            logEvents.YouZonedEvent += LogEvents_YouZonedEvent;
            logEvents.AfterPlayerChangedEvent += LogEvents_AfterPlayerChangedEvent;
            logEvents.SlainEvent += LogEvents_SlainEvent;
            logEvents.YouResurrectedEvent += LogEvents_YouResurrectedEvent;
            logEvents.TombstoneReceivedRemoteEvent += LogEvents_TombstoneReceivedRemoteEvent;
        }

        public List<SignalrTombstone> GetTombstones(string zone)
        {
            zone = Zones.TranslateToMapName(zone);
            var now = DateTime.UtcNow;
            lock (storeLock)
            {
                return tombstones.Values
                    .Where(a => !a.IsExpired(now) && Zones.TranslateToMapName(a.Zone) == zone)
                    .ToList();
            }
        }

        // Removes a tombstone from this user's map only; other users keep theirs.
        public void Delete(Guid id)
        {
            SignalrTombstone removed;
            lock (storeLock)
            {
                if (!tombstones.TryGetValue(id, out removed))
                {
                    return;
                }
                _ = tombstones.Remove(id);
                deleted[id] = removed.TimeOfDeathUtc.Add(SignalrTombstone.Lifetime);
            }
            TombstoneRemoved?.Invoke(this, removed);
        }

        private void LogEvents_PlayerLocationEvent(object sender, PlayerLocationEvent e)
        {
            if (e.IsTest)
            {
                return;
            }

            lastLocation = e.Location;
            lastLocationZone = Zones.TranslateToMapName(activePlayer?.Player?.Zone);
        }

        private void LogEvents_YouZonedEvent(object sender, YouZonedEvent e)
        {
            if (e.IsTest)
            {
                return;
            }

            // /who also raises this event without the player moving, so only forget the location
            // when the player really entered a zone or the zone is a different one.
            if (e.Line?.StartsWith("You have entered ") == true || Zones.TranslateToMapName(e.ShortName) != lastLocationZone)
            {
                lastLocation = null;
            }
        }

        private void LogEvents_AfterPlayerChangedEvent(object sender, AfterPlayerChangedEvent e)
        {
            lastLocation = null;
        }

        private void LogEvents_SlainEvent(object sender, SlainEvent e)
        {
            if (e.Victim != EQSpells.You || e.IsTest)
            {
                return;
            }

            var player = activePlayer?.Player;
            var zone = Zones.TranslateToMapName(player?.Zone);
            var location = lastLocation;
            // The player now stands at their bind point, and one death can print more than one line.
            lastLocation = null;
            if (location == null || string.IsNullOrWhiteSpace(player?.Name) || string.IsNullOrWhiteSpace(zone) || zone != lastLocationZone)
            {
                return;
            }

            var tombstone = new SignalrTombstone
            {
                Id = Guid.NewGuid(),
                Name = player.Name,
                Killer = e.Killer,
                TimeOfDeathUtc = e.TimeStamp.ToUniversalTime(),
                Server = player.Server ?? default,
                // The same zone string SignalrPlayerHub sends with locations, so the server puts the
                // tombstone in the same group as the players standing in that zone.
                Zone = player.Zone,
                GuildName = player.GuildName,
                Sharing = player.MapLocationSharing,
                X = location.Value.X,
                Y = location.Value.Y,
                Z = location.Value.Z
            };
            if (Add(tombstone) && player.Server.HasValue)
            {
                logEvents.Handle(new TombstoneShareEvent { Tombstone = tombstone });
            }
        }

        private void LogEvents_YouResurrectedEvent(object sender, YouResurrectedEvent e)
        {
            var player = activePlayer?.Player;
            if (string.IsNullOrWhiteSpace(player?.Name) || e.IsTest)
            {
                return;
            }

            // The log does not say which corpse was resurrected, so assume the newest one.
            SignalrTombstone newest;
            lock (storeLock)
            {
                newest = tombstones.Values
                    .Where(a => a.Name == player.Name && (!player.Server.HasValue || a.Server == player.Server.Value))
                    .OrderByDescending(a => a.TimeOfDeathUtc)
                    .FirstOrDefault();
                if (newest != null)
                {
                    _ = tombstones.Remove(newest.Id);
                }
            }

            if (newest != null)
            {
                TombstoneRemoved?.Invoke(this, newest);
            }

            // Send this even with no tombstone here (EQTool may have restarted since the death):
            // the server then clears the newest tombstone it holds for this player.
            if (player.Server.HasValue)
            {
                logEvents.Handle(new TombstoneShareEvent
                {
                    Removed = true,
                    Tombstone = newest ?? new SignalrTombstone { Name = player.Name, Server = player.Server.Value }
                });
            }
        }

        private void LogEvents_TombstoneReceivedRemoteEvent(object sender, TombstoneReceivedRemoteEvent e)
        {
            var tombstone = e.Tombstone;
            if (tombstone == null || tombstone.Id == Guid.Empty)
            {
                return;
            }

            if (e.Removed)
            {
                SignalrTombstone removed;
                lock (storeLock)
                {
                    if (!tombstones.TryGetValue(tombstone.Id, out removed))
                    {
                        return;
                    }
                    _ = tombstones.Remove(tombstone.Id);
                }
                TombstoneRemoved?.Invoke(this, removed);
            }
            else if (tombstone.X.HasValue && tombstone.Y.HasValue && tombstone.Z.HasValue && !string.IsNullOrWhiteSpace(tombstone.Zone))
            {
                _ = Add(tombstone);
            }
        }

        private bool Add(SignalrTombstone tombstone)
        {
            var now = DateTime.UtcNow;
            lock (storeLock)
            {
                foreach (var id in tombstones.Values.Where(a => a.IsExpired(now)).Select(a => a.Id).ToList())
                {
                    _ = tombstones.Remove(id);
                }
                foreach (var id in deleted.Where(a => a.Value <= now).Select(a => a.Key).ToList())
                {
                    _ = deleted.Remove(id);
                }

                if (tombstone.IsExpired(now) || tombstones.ContainsKey(tombstone.Id) || deleted.ContainsKey(tombstone.Id))
                {
                    return false;
                }
                tombstones[tombstone.Id] = tombstone;
            }
            TombstoneAdded?.Invoke(this, tombstone);
            return true;
        }
    }
}

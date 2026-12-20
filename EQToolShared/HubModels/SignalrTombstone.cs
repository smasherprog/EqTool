using System;

namespace EQToolShared.HubModels
{
    // A marker for where a player died. X, Y and Z are the player's last /loc in Zone before the death,
    // in the same order as "Your Location is" prints them.
    public class SignalrTombstone : BaseSignalRModel
    {
        // How long a tombstone stays on the map unless it is deleted or its owner is resurrected first.
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(2);

        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Killer { get; set; }
        public DateTime TimeOfDeathUtc { get; set; }

        public bool IsExpired(DateTime utcNow)
        {
            return TimeOfDeathUtc.Add(Lifetime) <= utcNow;
        }
    }
}

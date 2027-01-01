using System;
using System.Text.RegularExpressions;

namespace EQTool.Services
{
    public enum InOutCall
    {
        None,
        In,
        Out,
        StayOut
    }

    // An area effect to stay out of.
    public class InOutCast
    {
        // what the calls name it: "stun", "roar"
        public string Name { get; set; }

        // the soonest it can come again after the last one
        public TimeSpan Recast { get; set; }

        // the log lines that show it was just cast: it hit you, it hit someone else, or you resisted
        public Regex Seen { get; set; }
    }

    // Works out when it is safe to be in range of a mob with two area effects: a breath it casts
    // often, and a roar it casts now and then (Zlandicar's Stun Breath and Dragon Roar). The calls
    // are the same for everyone, whoever was hit, and come only from casts that were seen: a cast
    // that was due but that nobody saw is never assumed to have happened. Times are passed in, so a
    // fight can be replayed from a log.
    public class InOutCalls
    {
        // How late a cast can be. Logged fights had a 12 second breath come 13 to 15 seconds apart
        // and a 36 second roar 35 to 38.
        private static readonly TimeSpan Lateness = TimeSpan.FromSeconds(4);

        // how long before the next breath or roar to call everyone out
        public static readonly TimeSpan OutWarning = TimeSpan.FromSeconds(5);

        // a shorter trip than this isn't worth the risk
        public static readonly TimeSpan MinimumTimeIn = TimeSpan.FromSeconds(6);

        // one cast logs a line for each person it reaches
        private static readonly TimeSpan SameCast = TimeSpan.FromSeconds(3);

        // A breath and a roar can land together in either order, so after one of them the other gets a
        // moment to show up before STAY OUT is called, and IN can still be called that much late.
        private static readonly TimeSpan RoarWithBreath = TimeSpan.FromSeconds(1);

        private readonly InOutCast breath;
        private readonly InOutCast roar;


        private DateTime? lastBreath;
        private DateTime? lastRoar;
        private DateTime? breathCalledIn;

        public InOutCalls(InOutCast breath, InOutCast roar)
        {
            this.breath = breath;
            this.roar = roar;
        }

        // whether a fight is going on, which it can be for a moment before there is a call
        public bool IsActive { get; private set; }

        public InOutCall Call { get; private set; }

        // seconds left to stay in; only set while the call is IN
        public int SecondsLeft { get; private set; }

        // what is coming next, or what the calls are waiting to see
        public string Detail { get; private set; } = string.Empty;

        // whether it is known when both are due, in which case STAY OUT is for a roar coming too soon
        public bool AreBothKnown { get; private set; }

        public void BreathSeen(DateTime now)
        {
            if (!lastBreath.HasValue || now - lastBreath.Value >= SameCast)
            {
                lastBreath = now;
            }
            IsActive = true;
        }

        public void RoarSeen(DateTime now)
        {
            if (!lastRoar.HasValue || now - lastRoar.Value >= SameCast)
            {
                lastRoar = now;
            }
            IsActive = true;
        }

        public void Reset()
        {
            lastBreath = null;
            lastRoar = null;
            breathCalledIn = null;
            IsActive = false;
            Call = InOutCall.None;
        }

        public void Update(DateTime now)
        {
            // two breaths in a row and the last roar due went unseen: the fight is over or too far away
            var breathSeenLately = now - lastBreath < (breath.Recast + Lateness) * 2;
            var roarSeenLately = now - lastRoar < roar.Recast + Lateness;
            if (!breathSeenLately && !roarSeenLately)
            {
                IsActive = false;
                Call = InOutCall.None;
                return;
            }

            var nextBreath = NextDue(lastBreath, breath.Recast, now);
            var nextRoar = NextDue(lastRoar, roar.Recast, now);
            AreBothKnown = nextBreath.HasValue && nextRoar.HasValue;

            DateTime? safeUntil = null;
            if (AreBothKnown)
            {
                safeUntil = (nextBreath < nextRoar ? nextBreath : nextRoar) - OutWarning;
            }

            Call = NextCall(now, safeUntil);
            if (Call == InOutCall.In)
            {
                SecondsLeft = SecondsUntil(safeUntil.Value, now);
                Detail = $"{(nextBreath <= nextRoar ? breath.Name : roar.Name)} next";
            }
            else
            {
                SecondsLeft = 0;
                Detail = Describe(now, nextBreath, nextRoar);
            }
        }

        private InOutCall NextCall(DateTime now, DateTime? safeUntil)
        {
            if (Call == InOutCall.In && safeUntil > now)
            {
                return InOutCall.In;
            }

            if (safeUntil - lastBreath >= MinimumTimeIn && safeUntil - now >= MinimumTimeIn - RoarWithBreath)
            {
                breathCalledIn = lastBreath;
                return InOutCall.In;
            }

            if (Call == InOutCall.In)
            {
                return InOutCall.Out;
            }

            // without both timers there is no telling when it is safe, whichever one is missing
            if (!safeUntil.HasValue || breathCalledIn != lastBreath)
            {
                var lastSeen = lastRoar == null || lastBreath > lastRoar ? lastBreath : lastRoar;
                return now - lastSeen >= RoarWithBreath ? InOutCall.StayOut : Call;
            }

            return Call;
        }

        // When a cast is next due, which is in the past while it is running late. Null when it was
        // never seen, or the last one due went by unseen.
        private static DateTime? NextDue(DateTime? lastSeen, TimeSpan recast, DateTime now)
        {
            var due = lastSeen + recast;
            return now <= due + Lateness ? due : null;
        }

        // what someone who is out is waiting for
        private string Describe(DateTime now, DateTime? nextBreath, DateTime? nextRoar)
        {
            if (!nextRoar.HasValue)
            {
                return $"waiting to see a {roar.Name}";
            }
            if (!nextBreath.HasValue)
            {
                return $"waiting to see a {breath.Name}";
            }
            var name = nextBreath <= nextRoar ? breath.Name : roar.Name;
            var due = nextBreath <= nextRoar ? nextBreath.Value : nextRoar.Value;
            return due <= now ? $"{name} due now" : $"{name} in {SecondsUntil(due, now)}";
        }

        private static int SecondsUntil(DateTime time, DateTime now)
        {
            return (int)Math.Ceiling((time - now).TotalSeconds);
        }
    }
}

using EQTool.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace EQTool.Services.Handlers
{
    // Calls when to go in and out of range of a mob with area effects, so nobody is caught by one:
    // a banner in the overlay, and a word spoken each time the call changes.
    public class InOutCallsHandler : BaseHandler
    {
        private sealed class InOutMob
        {
            public string Name;
            public string Zone;      // zone short name
            public InOutCast Breath; // the area effect it casts often
            public InOutCast Roar;   // the one it casts now and then
        }

        // dragons share the same roar
        private static readonly InOutCast DragonRoar = new InOutCast
        {
            Name = "roar",
            Recast = TimeSpan.FromSeconds(36),
            Seen = new Regex(@"^(You flee in terror\.|You resist the Dragon Roar spell!)$", RegexOptions.Compiled)
        };

        // To add another mob, append a row below. Two in the same zone need different breaths to be
        // told apart.
        private static readonly InOutMob[] Mobs =
        {
            new InOutMob
            {
                Name = "Zlandicar",
                Zone = "necropolis",
                Breath = new InOutCast
                {
                    Name = "stun",
                    Recast = TimeSpan.FromSeconds(12),
                    Seen = new Regex(@"^(Your eardrums rupture\.|.+ staggers with intense pain\.|You resist the Stun Breath spell!)$", RegexOptions.Compiled)
                },
                Roar = DragonRoar
            }
        };

        private sealed class Fight
        {
            public InOutMob Mob;
            public InOutCalls Calls;
            public bool IsTest; // its casts came from the Test button
        }

        private readonly List<Fight> fights = Mobs.Select(a => new Fight { Mob = a, Calls = new InOutCalls(a.Breath, a.Roar) }).ToList();
        private readonly System.Windows.Threading.DispatcherTimer ticker;

        // the fight being called
        private Fight current;
        private InOutCall announced = InOutCall.None;
        private string shownText;
        private string shownDetail;

        public InOutCallsHandler(BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            ticker = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(200)
            };
            ticker.Tick += (s, e) => Tick(DateTime.UtcNow);

            logEvents.LineEvent += LogEvents_LineEvent;
            logEvents.SlainEvent += LogEvents_SlainEvent;
            // a /who raises this too, for the zone you are still in
            logEvents.YouZonedEvent += (s, e) => Stop(a => !string.Equals(a.Mob.Zone, e.ShortName, StringComparison.OrdinalIgnoreCase));
            logEvents.CampEvent += (s, e) => Stop(a => true);
            logEvents.BeforePlayerChangedEvent += (s, e) => Stop(a => true);
        }

        // whether a line shows an area effect that in and out calls are made for
        public static bool IsCalledFor(LineEvent e, string zone)
        {
            return Mobs.Any(a => IsInZone(a, e, zone) && (a.Breath.Seen.IsMatch(e.Line) || a.Roar.Seen.IsMatch(e.Line)));
        }

        // the Test button works from any zone
        private static bool IsInZone(InOutMob mob, LineEvent e, string zone)
        {
            return e.IsTest || string.Equals(mob.Zone, zone, StringComparison.OrdinalIgnoreCase);
        }

        private void LogEvents_LineEvent(object sender, LineEvent e)
        {
            var zone = activePlayer?.Player?.Zone;
            foreach (var fight in fights.Where(a => IsInZone(a.Mob, e, zone)))
            {
                var isBreath = fight.Mob.Breath.Seen.IsMatch(e.Line);
                if (!isBreath && !fight.Mob.Roar.Seen.IsMatch(e.Line))
                {
                    continue;
                }

                // the Test button's made-up casts must never lead to a call in a real fight
                if (e.IsTest && !fight.IsTest && fight.Calls.IsActive)
                {
                    continue;
                }
                if (fight.IsTest != e.IsTest)
                {
                    fight.Calls.Reset();
                    fight.IsTest = e.IsTest;
                }

                // mobs share a roar, so it doesn't take over from a fight that is going on
                if (isBreath || current?.Calls.IsActive != true)
                {
                    current = fight;
                }
                if (isBreath)
                {
                    fight.Calls.BreathSeen(DateTime.UtcNow);
                }
                else
                {
                    fight.Calls.RoarSeen(DateTime.UtcNow);
                }
                // The call itself waits for the next tick, when every line logged along with this
                // one has been read.
                ticker.Start();
            }
        }

        private void LogEvents_SlainEvent(object sender, SlainEvent e)
        {
            if (string.Equals(e.Victim?.Trim(), current?.Mob.Name, StringComparison.OrdinalIgnoreCase))
            {
                Stop(a => a == current);
            }
        }

        // camping raises its event on a background thread
        private void Stop(Func<Fight, bool> isOver)
        {
            appDispatcher.DispatchUI(() =>
            {
                foreach (var fight in fights.Where(isOver))
                {
                    fight.Calls.Reset();
                }
                Announce();
            });
        }

        internal bool IsTicking => ticker.IsEnabled;

        // takes the clock as a parameter so tests can step through a fight without waiting on it
        internal void Tick(DateTime now)
        {
            current?.Calls.Update(now);
            Announce();
        }

        private void Announce()
        {
            var call = current?.Calls.Call ?? InOutCall.None;
            if (current?.Calls.IsActive != true)
            {
                ticker.Stop();
            }

            if (call != announced)
            {
                announced = call;
                if (call != InOutCall.None && (activePlayer?.Player?.InOutCallsAudio ?? false))
                {
                    textToSpeach.Say(GetSpeech(call));
                }
            }

            string text = null;
            string detail = null;
            if (call != InOutCall.None && (activePlayer?.Player?.InOutCallsOverlay ?? false))
            {
                text = GetText(call);
                detail = current.Calls.Detail;
            }
            if (text == shownText && detail == shownDetail)
            {
                return;
            }
            shownText = text;
            shownDetail = detail;
            logEvents.Handle(new InOutBannerEvent
            {
                Text = text,
                Detail = detail,
                ForeGround = call == InOutCall.In ? Brushes.Lime : Brushes.Red
            });
        }

        private string GetSpeech(InOutCall call)
        {
            switch (call)
            {
                case InOutCall.In:
                    return "In";
                case InOutCall.StayOut:
                    return current.Calls.AreBothKnown ? $"Stay out, {current.Mob.Roar.Name}" : "Stay out";
                default:
                    return "Out";
            }
        }

        private string GetText(InOutCall call)
        {
            switch (call)
            {
                case InOutCall.In:
                    return $"IN {current.Calls.SecondsLeft}";
                case InOutCall.StayOut:
                    return "STAY OUT";
                default:
                    return "OUT";
            }
        }
    }
}

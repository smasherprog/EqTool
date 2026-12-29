using EQTool.Models;
using EQToolShared;
using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;

namespace EQTool.Services.Handlers
{
    // Counts how many targets a bard's area song reached: one landing message or resist per target.
    public class BardCountHandler : BaseHandler
    {
        // Every bard song that hits more than one enemy, with its cast_on_other message from
        // spells_us.txt. Listed here because EQSpells leaves some of them out (see IgnoreSpells).
        public static readonly IReadOnlyDictionary<string, string> LandedMessages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Chords of Dissonance", "winces." },
            { "Denon's Disruptive Discord", "winces." },
            { "Denon's Dissension", "winces." },
            { "Kelin's Lucid Lullaby", "'s head nods." },
            { "Largo's Melodic Binding", "is bound in strands of solid music." },
            { "Angstlich's Appalling Screech", "flees in terror." },
            { "Denon's Desperate Dirge", "staggers back a step." },
            { "Selo's Chords of Cessation", "is bound in chords of music." },
            { "Selo's Assonant Strane", "is bound by silver strands of music." },
            { "Song of Midnight", "flees in nocturnal terror." },
            { "Denon's Bereavement", "convulses." }
        };

        // Messages other spells use too (Cannibalize also makes its caster wince), so they don't say
        // which song landed, and one on its own is probably not a song at all.
        public static readonly IReadOnlyCollection<string> SharedMessages = new[] { "winces.", "'s head nods.", "flees in terror." };

        // Log times are whole seconds, so one song's lines can be stamped a second apart. Songs take
        // three seconds to sing, so this never reaches the next one.
        private const int WindowMillis = 1500;

        private readonly Regex resistRegex = new Regex(@"^Your target resisted the (?<song>.+) spell\.$", RegexOptions.Compiled);
        private readonly List<Burst> bursts = new List<Burst>();

        public BardCountHandler(BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            logEvents.LineEvent += LogEvents_LineEvent;
        }

        private void LogEvents_LineEvent(object sender, LineEvent e)
        {
            // the class is unknown until it's detected, so only a known non-bard is skipped
            var playerClass = activePlayer.Player?.PlayerClass;
            if (playerClass.HasValue && playerClass != PlayerClasses.Bard)
            {
                return;
            }

            var resist = resistRegex.Match(e.Line);
            if (resist.Success)
            {
                var song = resist.Groups["song"].Value.Replace('`', '\'');
                if (LandedMessages.TryGetValue(song, out var message))
                {
                    var burst = GetBurst(message, e.TimeStamp);
                    burst.Resists++;
                    burst.ResistedSong = song;
                }
                return;
            }

            var landed = GetLandedMessage(e.Line);
            if (landed != null && !IsPlayer(e.Line.Substring(0, e.Line.Length - landed.Length).Trim()))
            {
                GetBurst(landed, e.TimeStamp).Hits++;
            }
        }

        // Shamans wince whenever they cast Cannibalize, and in a raid two of them often do it together.
        // Players are told apart by their name, as in SlainHandler: only letters, and no NPC has it.
        private static bool IsPlayer(string name)
        {
            return name.All(char.IsLetter) && !MasterNPCList.NPCs.Contains(name);
        }

        // The song message a line ends with, or null. Two longer messages end like Denon's Bereavement:
        // Cloud of Discord's "Your body convulses." and the one some NPC strikes use.
        public static string GetLandedMessage(string line)
        {
            return line.StartsWith("Your ", StringComparison.Ordinal) || line.EndsWith("falls to the ground and convulses.", StringComparison.Ordinal)
                ? null
                : LandedMessages.Values.FirstOrDefault(a => line.EndsWith(a, StringComparison.Ordinal));
        }

        // Bursts are kept per message, so songs twisted close together are counted separately.
        private Burst GetBurst(string message, DateTime time)
        {
            var burst = bursts.FirstOrDefault(a => a.Message == message && Math.Abs((time - a.Start).TotalMilliseconds) <= WindowMillis);
            if (burst == null)
            {
                burst = new Burst { Message = message, Start = time };
                bursts.Add(burst);
                _ = Task.Delay(WindowMillis).ContinueWith(_ => appDispatcher.DispatchUI(() => Report(burst)), TaskScheduler.Default);
            }
            return burst;
        }

        private void Report(Burst burst)
        {
            _ = bursts.Remove(burst);

            var shared = SharedMessages.Contains(burst.Message);
            if (shared && burst.Resists == 0 && burst.Hits < 2)
            {
                return;
            }

            var parts = new List<string> { $"{burst.Hits + burst.Resists} Total" };
            if (burst.Hits > 0)
            {
                parts.Add($"{burst.Hits} Hit{(burst.Hits == 1 ? "" : "s")}");
            }
            if (burst.Resists > 0)
            {
                parts.Add($"{burst.Resists} Resist{(burst.Resists == 1 ? "" : "s")}");
            }
            var text = string.Join(" | ", parts);

            // a resist names its song, but hits with a shared message may not all be from that song
            var song = !shared ? LandedMessages.First(a => a.Value == burst.Message).Key
                : burst.Hits == 0 ? burst.ResistedSong
                : null;
            if (song != null)
            {
                text = $"{song}: {text}";
            }

            debugOutput.WriteLine($"{burst.Start:HH:mm:ss} {text}", OutputType.Spells);

            if (activePlayer.Player?.BardCountTextAlert == true)
            {
                logEvents.Handle(new OverlayEvent { Text = text, ForeGround = Brushes.Yellow, Duration = TimeSpan.FromSeconds(3) });
            }
            if (activePlayer.Player?.BardCountAudio == true)
            {
                textToSpeach.Say(text);
            }
        }

        private class Burst
        {
            public string Message;
            public string ResistedSong;
            public DateTime Start;
            public int Hits;
            public int Resists;
        }
    }
}

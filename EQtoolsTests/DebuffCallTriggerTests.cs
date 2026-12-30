using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using Visibility = System.Windows.Visibility;

namespace EQtoolsTests
{
    // The built-in Shaman Slow, Enchanter Slow, Tash, Malo and Malosini triggers: a call (another
    // player's in ooc, a shout or guild chat, or yours in ooc or a shout) shows and says
    // "<name> on <mob>" and starts a timer for the spell, filed under the mob called.
    [TestClass]
    public class DebuffCallTriggerTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly SpellWindowViewModel spellWindowViewModel;

        public DebuffCallTriggerTests()
        {
            spellWindowViewModel = container.Resolve<SpellWindowViewModel>();
            logParser = container.Resolve<LogParser>();
            var settings = container.Resolve<EQToolSettings>();
            settings.Triggers.Add(BuiltInTriggers.CreateShamanSlow());
            settings.Triggers.Add(BuiltInTriggers.CreateEnchanterSlow());
            settings.Triggers.Add(BuiltInTriggers.CreateTash());
            settings.Triggers.Add(BuiltInTriggers.CreateMalo());
            settings.Triggers.Add(BuiltInTriggers.CreateMalosini());
        }

        private static List<Trigger> CallTriggers()
        {
            return new List<Trigger>
            {
                BuiltInTriggers.CreateShamanSlow(),
                BuiltInTriggers.CreateEnchanterSlow(),
                BuiltInTriggers.CreateTash(),
                BuiltInTriggers.CreateMalo(),
                BuiltInTriggers.CreateMalosini()
            };
        }

        private List<TimerViewModel> Timers(string spell)
        {
            return spellWindowViewModel.SpellList.OfType<TimerViewModel>().Where(a => a.Name == spell).ToList();
        }

        // the ways players made these calls in real logs; each fires its own trigger and no other
        [TestMethod]
        [DataRow("Shaman Slow", "Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", "a fiery watcher")]
        [DataRow("Shaman Slow", "Cannitruck says out of character, 'GL -- SHM SLOW -- a fiery watcher Ya, I said it!'", "a fiery watcher")]
        [DataRow("Shaman Slow", "Asemondus says out of character, 'LA -- Shaman slowed < A Sky Defender >'", "A Sky Defender")]
        [DataRow("Shaman Slow", "Riyos shouts, 'GL  -- Shammy Slowed -- << a shimmering green drake >>'", "a shimmering green drake")]
        [DataRow("Shaman Slow", "Mathist says out of character, 'Shaman SLOWED Lord Feshlak'", "Lord Feshlak")]
        [DataRow("Shaman Slow", "Backrolls shouts, 'LA SHM SLOW >> an emerald sky defender'", "an emerald sky defender")]
        [DataRow("Shaman Slow", "Rathena tells the guild, 'SHM SLOW -- Zlandicar'", "Zlandicar")]
        [DataRow("Shaman Slow", "Hansumbox tells the guild, 'SHM SLOW -- The Final Arbiter'", "The Final Arbiter")]
        [DataRow("Shaman Slow", "Gabes says out of character, 'SHM SLOW -- Zordak Ragefir '", "Zordak Ragefir")]
        [DataRow("Enchanter Slow", "Poppee says out of character, 'ENC SLOW -- an ancient sentry'", "an ancient sentry")]
        [DataRow("Enchanter Slow", "Tashbox shouts, 'ENCH SLOW -- The Final Arbiter'", "The Final Arbiter")]
        [DataRow("Enchanter Slow", "Paramnesya says out of character, 'ENC SLOWED - Vulak`Aerr'", "Vulak`Aerr")]
        [DataRow("Enchanter Slow", "Paramnesya says out of character, 'Vulak`Aerr ENC SLOWED'", "Vulak`Aerr")]
        [DataRow("Enchanter Slow", "Poppee tells the guild, 'ENCHANTER Slowed -- an ancient sentry;  Beat the Shamans!'", "an ancient sentry")]
        [DataRow("Tash", "Tashbox tells the guild, 'Master of the Guard Tashed -- '", "Master of the Guard")]
        [DataRow("Tash", "Poppee says out of character, 'Tash -- an ancient sentry'", "an ancient sentry")]
        [DataRow("Tash", "Elci says out of character, 'TASH -- an ancient guardian'", "an ancient guardian")]
        [DataRow("Tash", "Qyzx says out of character, '    <TASH>  a glimmering drake'", "a glimmering drake")]
        [DataRow("Tash", "Kolor tells the guild, 'TASH -- a lava dancer --'", "a lava dancer")]
        [DataRow("Tash", "Remillusionist says out of character, ''TASH - 'an elder onyx drake ''", "an elder onyx drake")]
        [DataRow("Tash", "Paramnesya says out of character, 'Wind of Tash -- Vulak`Aerr'", "Vulak`Aerr")]
        [DataRow("Tash", "Tashbox says out of character, 'GG  TASH -- The Final Arbiter'", "The Final Arbiter")]
        [DataRow("Tash", "Headstrongx tells the guild, 'TASH -- Ikatiar the Venom  '", "Ikatiar the Venom")]
        [DataRow("Malo", "Gamdail says out of character, '<MALO> Vulak`Aerr'", "Vulak`Aerr")]
        [DataRow("Malo", "Asemondus says out of character, 'GL -- Malo on < Vulak`Aerr >'", "Vulak`Aerr")]
        [DataRow("Malo", "Cannitruck says out of character, 'MALO -- a shimmering green drake'", "a shimmering green drake")]
        [DataRow("Malo", "Riyos says out of character, 'GL -- Maloed (-45 resists) -- << Lord Feshlak >>'", "Lord Feshlak")]
        [DataRow("Malo", "Herione says out of character, 'LA MALO > > a fiery watcher'", "a fiery watcher")]
        [DataRow("Malo", "Backrolls says out of character, 'LA MALO >>> Cyndor Lightningfang'", "Cyndor Lightningfang")]
        [DataRow("Malo", "Asemondus says out of character, 'Malo'd > a cerulean sky gazer <'", "a cerulean sky gazer")]
        [DataRow("Malosini", "Conana tells the guild, 'MALOSINI -- Vaniki'", "Vaniki")]
        [DataRow("Malosini", "Rathena tells the guild, 'Malosini -- Zlandicar'", "Zlandicar")]
        [DataRow("Malosini", "Azoc tells the guild, 'SINI -- The Final Arbiter'", "The Final Arbiter")]
        // your own calls, in ooc or a shout
        [DataRow("Shaman Slow", "You say out of character, 'SHM SLOW -- a fiery watcher'", "a fiery watcher")]
        [DataRow("Tash", "You shout, 'TASH -- Master of the Guard'", "Master of the Guard")]
        [DataRow("Malosini", "You say out of character, 'MALOSINI -- The Final Arbiter'", "The Final Arbiter")]
        public void CallsMatchWithTheirTarget(string triggerName, string line, string target)
        {
            foreach (var trigger in CallTriggers())
            {
                var matched = trigger.Matches(line);
                Assert.AreEqual(trigger.TriggerName == triggerName, matched, $"{trigger.TriggerName}: {line}");
                if (matched)
                {
                    Assert.AreEqual(target, trigger.Expand("{target}"));
                }
            }
        }

        [TestMethod]
        [DataRow("Boostquad says out of character, 'ROLL ON SIDEBY! SHAMAN SLOW WHEN ABLE'")]
        [DataRow("Scuzel says out of character, 'still want that SHM slow plz'")]
        [DataRow("Paramnesya says out of character, 'get a shaman slow'")]
        [DataRow("Soandso says out of character, 'Shaman slowed it'")]
        [DataRow("Venpunch tells the guild, 'ench is otw, just get it slowed'")]
        [DataRow("Rathena tells the guild, 'slow under 1 min'")]
        [DataRow("Gominola tells the guild, 'need TASH??'")]
        [DataRow("Rathina tells the guild, 'where da tash sticks?'")]
        [DataRow("Kingtearbox tells the guild, 'COTH -- Tashbox'")]
        [DataRow("Quintessa says, 'Tashijan is being healed with elixir'")]
        [DataRow("Opyx tells the guild, 'tash or malo?'")]
        [DataRow("Rathena tells the guild, 'hansum is malo'd'")]
        [DataRow("Soandso tells the guild, 'the boss is tashed'")]
        // a macro that cut the mob's name short, or fired with no target and named the caller
        [DataRow("Remillusionist says out of character, 'TASH - Lord Feshla''")]
        [DataRow("Cannitruck says out of character, 'MALO -- Cannitruck'")]
        [DataRow("Hansumbox tells the guild, 'MALO -- Hansumbox'")]
        // other channels: say, group, and your own guild chat
        [DataRow("Rathena tells the group, 'SHM SLOW -- Zlandicar'")]
        [DataRow("Rathena says, 'SHM SLOW -- Zlandicar'")]
        [DataRow("You say to your guild, 'TASH -- Zlandicar'")]
        [DataRow("You say, 'TASH -- Zlandicar'")]
        public void OtherLinesDoNotFire(string line)
        {
            foreach (var trigger in CallTriggers())
            {
                Assert.IsFalse(trigger.Matches(line), $"{trigger.TriggerName}: {line}");
            }
        }

        // your macro fired with yourself targeted
        [TestMethod]
        [DataRow("You say out of character, 'MALO -- Pigy'")]
        [DataRow("You shout, 'TASH -- Pigy'")]
        public void YourCallNamingYouDoesNotFire(string line)
        {
            foreach (var trigger in CallTriggers())
            {
                trigger.PlayerName = "Pigy";
                Assert.IsFalse(trigger.Matches(line), $"{trigger.TriggerName}: {line}");
            }
        }

        [TestMethod]
        [DataRow("Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", "Turgur's Insects", 6 * 60)]
        [DataRow("Poppee says out of character, 'ENC SLOW -- a fiery watcher'", "Forlorn Deeds", 3 * 60)]
        [DataRow("Elci says out of character, 'TASH -- a fiery watcher'", "Tashanian", 13 * 60)]
        [DataRow("Cannitruck says out of character, 'MALO -- a fiery watcher'", "Malo", 13 * 60)]
        [DataRow("Conana tells the guild, 'MALOSINI -- a fiery watcher'", "Malosini", (20 * 60) + 30)]
        [DataRow("You shout, 'MALO -- a fiery watcher'", "Malo", 13 * 60)]
        public void CallStartsTheSpellsTimerUnderTheMob(string line, string spell, int seconds)
        {
            logParser.Push(line, DateTime.Now);

            var timer = Timers(spell).Single();
            Assert.AreEqual(" a fiery watcher", timer.GroupName);
            Assert.AreEqual(TimeSpan.FromSeconds(seconds), timer.TotalDuration);
        }

        [TestMethod]
        [DataRow("Shaman Slow", "Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", "Shaman Slow on a fiery watcher")]
        [DataRow("Enchanter Slow", "Poppee says out of character, 'ENC SLOW -- an ancient sentry'", "Enchanter Slow on an ancient sentry")]
        [DataRow("Tash", "Elci says out of character, 'TASH -- an ancient guardian'", "Tash on an ancient guardian")]
        [DataRow("Malo", "Asemondus says out of character, 'GL -- Malo on < Vulak`Aerr >'", "Malo on Vulak`Aerr")]
        [DataRow("Malosini", "Rathena tells the guild, 'Malosini -- Zlandicar'", "Malosini on Zlandicar")]
        public void CallShowsAndSaysTheDebuffAndMob(string triggerName, string line, string expected)
        {
            var trigger = CallTriggers().Single(x => x.TriggerName == triggerName);
            Assert.IsTrue(trigger.Matches(line));

            var output = trigger.GetEffectiveBasic();
            Assert.IsTrue(output.DisplayTextEnabled);
            Assert.AreEqual(expected, trigger.Expand(output.DisplayText));
            Assert.AreEqual(TriggerAudioType.TextToSpeech, output.AudioType);
            Assert.AreEqual(expected, trigger.Expand(output.TtsText));
        }

        [TestMethod]
        public void EachMobGetsItsOwnTimerAndARecallRefreshesIt()
        {
            logParser.Push("Cannitruck says out of character, 'GL -- SHM SLOW -- a fiery watcher Ya, I said it!'", DateTime.Now);
            logParser.Push("Cannitruck says out of character, 'GL -- SHM SLOW -- a fiery watcher Ya, I said it!'", DateTime.Now);
            logParser.Push("Herione says out of character, 'LA SHAMAN SLOWED > > an elder onyx drake'", DateTime.Now);

            var groups = Timers("Turgur's Insects").Select(a => a.GroupName).OrderBy(a => a).ToList();
            CollectionAssert.AreEqual(new[] { " a fiery watcher", " an elder onyx drake" }, groups);
        }

        [TestMethod]
        public void SlowAndTashOnOneMobShareItsGroup()
        {
            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);
            logParser.Push("Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", DateTime.Now);

            Assert.AreEqual(" a fiery watcher", Timers("Tashanian").Single().GroupName);
            Assert.AreEqual(" a fiery watcher", Timers("Turgur's Insects").Single().GroupName);
        }

        // the next mob of the same name is called while the first one's timer would still be running
        [TestMethod]
        public void CallAfterAKillStartsANewTimer()
        {
            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);
            logParser.Push("A fiery watcher has been slain by Elci!", DateTime.Now);
            Assert.IsEmpty(Timers("Tashanian"));

            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);

            var timer = Timers("Tashanian").Single();
            Assert.AreEqual(" a fiery watcher", timer.GroupName);
            Assert.AreEqual(TimeSpan.FromMinutes(13), timer.TotalRemainingDuration);
        }

        [TestMethod]
        public void CallAfterTheSpellWoreOffShowsItsTimerAgain()
        {
            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);
            logParser.Push("Your Tashanian spell has worn off.", DateTime.Now);
            Assert.IsEmpty(Timers("Tashanian"));

            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);

            Assert.AreEqual(TimeSpan.FromMinutes(13), Timers("Tashanian").Single().TotalRemainingDuration);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void TimerEndedOnlyFiresWhileTheMobIsAlive(bool killed)
        {
            var tash = container.Resolve<EQToolSettings>().Triggers.Last(a => a.BuiltInId == BuiltInTriggers.TashBuiltInId);
            container.Resolve<EQToolSettings>().Triggers.RemoveAll(a => a != tash);
            tash.TimerEnded = new TriggerTimerEnded
            {
                Enabled = true,
                Output = new TriggerOutput { AudioType = TriggerAudioType.TextToSpeech, TtsText = "tash ended" }
            };
            var spoken = new List<string>();
            ((TextToSpeachFake)container.Resolve<ITextToSpeach>()).TextToSpeachCallback = spoken.Add;

            logParser.Push("Elci says out of character, 'TASH -- a fiery watcher'", DateTime.Now);
            if (killed)
            {
                logParser.Push("A fiery watcher has been slain by Elci!", DateTime.Now);
            }
            container.Resolve<TriggerTimerManager>().Tick(DateTime.UtcNow.AddMinutes(14));

            Assert.AreEqual(!killed, spoken.Contains("tash ended"));
        }

        // Chat writes "a fiery watcher" where a landing line starts "A fiery watcher", and the window
        // groups by exact name, so the timer joins the group already shown, whichever came first.
        [TestMethod]
        public void TimerJoinsTheMobsGroupWhateverItsCase()
        {
            spellWindowViewModel.TryAdd(new SpellViewModel
            {
                GroupName = " A fiery watcher",
                Name = "Ensnare",
                IsTargetPlayer = false,
                TotalDuration = TimeSpan.FromMinutes(2),
                TotalRemainingDuration = TimeSpan.FromMinutes(2)
            });
            logParser.Push("Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", DateTime.Now);

            Assert.AreEqual(" A fiery watcher", Timers("Turgur's Insects").Single().GroupName);
        }

        [TestMethod]
        public void SpellJoinsTheTimersGroupWhateverItsCase()
        {
            logParser.Push("Herione says out of character, 'LA SHAMAN SLOWED > > a fiery watcher'", DateTime.Now);
            var spell = new SpellViewModel
            {
                GroupName = " A fiery watcher",
                Name = "Ensnare",
                IsTargetPlayer = false,
                TotalDuration = TimeSpan.FromMinutes(2),
                TotalRemainingDuration = TimeSpan.FromMinutes(2)
            };
            spellWindowViewModel.TryAdd(spell);

            Assert.AreEqual(" a fiery watcher", spell.GroupName);
        }

        // more than 10 groups of spells, on players and of a class that isn't yours, turns raid mode on
        private void StartRaidMode()
        {
            for (var i = 0; i < 11; i++)
            {
                spellWindowViewModel.TryAdd(new SpellViewModel
                {
                    GroupName = "Raider" + (char)('a' + i),
                    Name = "Talisman of the Tribunal",
                    IsTargetPlayer = true,
                    Classes = new Dictionary<PlayerClasses, int> { { PlayerClasses.Shaman, 60 } },
                    TotalDuration = TimeSpan.FromMinutes(30),
                    TotalRemainingDuration = TimeSpan.FromMinutes(30)
                });
            }
        }

        // raid mode hides what's on other players, but the mob's debuffs matter to everyone
        [TestMethod]
        [DataRow("a fiery watcher", Visibility.Visible)]
        [DataRow("Zlandicar", Visibility.Visible)]
        [DataRow("Zordak Ragefir", Visibility.Visible)] // not in the NPC list
        [DataRow("Soandso", Visibility.Collapsed)] // a player
        public void RaidModeShowsCallsOnMobsButNotPlayers(string target, Visibility expected)
        {
            StartRaidMode();
            logParser.Push($"Elci says out of character, 'TASH -- {target}'", DateTime.Now);
            logParser.Push($"Cannitruck says out of character, 'MALO -- {target}'", DateTime.Now);
            logParser.Push($"Conana tells the guild, 'MALOSINI -- {target}'", DateTime.Now);
            spellWindowViewModel.UpdateSpells(100);

            Assert.IsTrue(spellWindowViewModel.RaidModeEnabled);
            foreach (var spell in new[] { "Tashanian", "Malo", "Malosini" })
            {
                Assert.AreEqual(expected, Timers(spell).Single().ColumnVisibility, spell);
            }
        }

        [TestMethod]
        [DataRow(EQSpells.SpaceYou)]
        [DataRow(CustomTimer.CustomerTime)]
        [DataRow(" Ring War Wave 3")]
        public void RaidModeKeepsTimersThatAreNotOnAPlayer(string groupName)
        {
            StartRaidMode();
            spellWindowViewModel.TryAdd(new TimerViewModel
            {
                GroupName = groupName,
                Name = "Some Timer",
                TotalDuration = TimeSpan.FromMinutes(5),
                TotalRemainingDuration = TimeSpan.FromMinutes(5)
            });
            spellWindowViewModel.UpdateSpells(100);

            Assert.IsTrue(spellWindowViewModel.RaidModeEnabled);
            Assert.AreEqual(Visibility.Visible, Timers("Some Timer").Single().ColumnVisibility);
        }
    }
}

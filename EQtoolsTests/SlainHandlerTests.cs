using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class SlainHandlerTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly LogEvents logEvents;
        private readonly SpellWindowViewModel spellWindowViewModel;
        private int CalledCounter = 0;

        public SlainHandlerTests()
        {
            logParser = container.Resolve<LogParser>();
            logEvents = container.Resolve<LogEvents>();
            spellWindowViewModel = container.Resolve<SpellWindowViewModel>();
            player.Player.Level = 54;
            player.Player.PlayerClass = PlayerClasses.Cleric;
        }

        [TestMethod]
        public void HappyPathAllThreeMessages()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("a frost giant scout", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void HappyPathAllThreeMessagesWithNumberIncrement()
        {
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            var spells = container.Resolve<SpellWindowViewModel>();

            Assert.HasCount(3 + Zones.Boats.Count, spells.SpellList);
        }

        [TestMethod]
        public void YouSlainShouldNotShowUp()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("a frost giant scout", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };
            logParser.Push("You have been slain by Ajorek the Crimson Fang!", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            Assert.AreEqual(0, CalledCounter);
        }

        [TestMethod]
        public void SlainInMiddle()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("a frost giant scout", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };

            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }


        [TestMethod]
        public void SlainAtEnd()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("a frost giant scout", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };

            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain0()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };

            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Lilrez begins to cast a spell.", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain1()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("a skeleton", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };

            logParser.Push("You crush a skeleton for 46 points of damage.", DateTime.Now);
            logParser.Push("You have slain a skeleton!", DateTime.Now);
            logParser.Push("Your Location is -0.26, 1844.07, -14.98", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain2()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("Robobard", e.Victim);
                Assert.AreEqual("Sontalak", e.Killer);
                CalledCounter++;
            };

            logParser.Push("Sontalak claws Robobard for 425 points of damage.", DateTime.Now);
            logParser.Push("Robobard has been slain by Sontalak!", DateTime.Now);
            logParser.Push("Sontalak says 'Ack!  I must be careful not to step on that body, it tastes much better when it is still crunchy, not pulped!'", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain3()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("Marantula", e.Victim);
                Assert.AreEqual("an ancient wyvern", e.Killer);
                CalledCounter++;
            };

            logParser.Push("An ancient wyvern hits Marantula for 196 points of damage.", DateTime.Now);
            logParser.Push("Marantula has been slain by an ancient wyvern!", DateTime.Now);
            logParser.Push("Your Location is -388.49, -751.23, 43.72", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain5()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                if (e.Victim == "Marantula")
                {
                    Assert.AreEqual("Marantula", e.Victim);
                    Assert.AreEqual("an ancient wyvern", e.Killer);
                }
                else
                {
                    Assert.AreEqual("Gluwen", e.Victim);
                    Assert.AreEqual("an ancient wyvern", e.Killer);
                }
                CalledCounter++;
            };

            logParser.Push("An ancient wyvern hits Marantula for 196 points of damage.", DateTime.Now);
            logParser.Push("Marantula has been slain by an ancient wyvern!", DateTime.Now);
            logParser.Push("Gluwen has been slain by an ancient wyvern!", DateTime.Now);
            Assert.AreEqual(2, CalledCounter);
        }

        [TestMethod]
        public void Slain6()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                Assert.AreEqual("Faction Slain", e.Victim);
                Assert.AreEqual("You", e.Killer);
                CalledCounter++;
            };

            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Lilrez begins to cast a spell.", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        [TestMethod]
        public void Slain7()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                if (e.Victim == "Marantula")
                {
                    Assert.AreEqual("Marantula", e.Victim);
                    Assert.AreEqual("an ancient wyvern", e.Killer);
                }
                else
                {
                    Assert.AreEqual("Faction Slain", e.Victim);
                    Assert.AreEqual("You", e.Killer);
                }
                CalledCounter++;
            };
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Lilrez begins to cast a spell.", DateTime.Now);
            logParser.Push("An ancient wyvern hits Marantula for 196 points of damage.", DateTime.Now);
            logParser.Push("Marantula has been slain by an ancient wyvern!", DateTime.Now);
            Assert.AreEqual(2, CalledCounter);
        }

        [TestMethod]
        public void MultipleFactionMessages()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            Assert.AreEqual(3, CalledCounter);
        }

        [TestMethod]
        public void Slain9()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Marantula has been slain by an ancient wyvern!", DateTime.Now);
            logParser.Push("Gluwen has been slain by an ancient wyvern!", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            Assert.AreEqual(5, CalledCounter);
        }

        [TestMethod]
        public void MultipleExpMessages()
        {
            var expkillcount = 0;
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                if (e.Victim == "a frost giant scout")
                {
                    CalledCounter++;
                }
                else
                {
                    Assert.AreEqual("Exp Slain", e.Victim);
                    Assert.AreEqual("You", e.Killer);
                    expkillcount++;
                }
            };
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            logParser.Push("You gain experience!!", DateTime.Now);
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);

            Assert.AreEqual(2, expkillcount);
            Assert.AreEqual(1, CalledCounter);
        }


        [TestMethod]
        public void MultipleSlainMessages()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };

            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);

            Assert.AreEqual(3, CalledCounter);
        }


        [TestMethod]
        public void MultipleFactionMessagesDifferent()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Your faction standing with ClawsofVeeshan got better.", DateTime.Now);
            logParser.Push("Your faction standing with Coldain got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Knight got better.", DateTime.Now);
            logParser.Push("Your faction standing with Doesntmatter got better.", DateTime.Now);
            logParser.Push("Your faction standing with Kromrif got worse.", DateTime.Now);
            logParser.Push("Your faction standing with Kromzek got worse.", DateTime.Now);
            logParser.Push("Jaerlin pierces a Drakkel Dire Wolf for 42 points of damage.", DateTime.Now);
            Assert.AreEqual(3, CalledCounter);
        }

        [TestMethod]
        public void SlainFactionTest()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };
            logParser.Push("You have slain a zol ghoul knight!", DateTime.Now);
            logParser.Push("Your faction standing with FrogloksofGuk got better.", DateTime.Now);
            logParser.Push("Your faction standing with UndeadFrogloksofGuk could not possibly get any worse.", DateTime.Now);
            logParser.Push("Varer judges you amiably -- You would probably win this fight..it's not certain though.", DateTime.Now);

            logParser.Push("Varer slices a wan ghoul knight for 24 points of damage.", DateTime.Now);
            logParser.Push("You have slain a wan ghoul knight!", DateTime.Now);
            logParser.Push("Varer slices a wan ghoul knight for 24 points of damage.", DateTime.Now);
            logParser.Push("You have slain a zol ghoul knight!", DateTime.Now);
            logParser.Push("Your faction standing with FrogloksofGuk got better.", DateTime.Now);
            logParser.Push("Your faction standing with UndeadFrogloksofGuk could not possibly get any worse.", DateTime.Now);
            logParser.Push("Varer judges you amiably -- You would probably win this fight..it's not certain though.", DateTime.Now);
            Assert.AreEqual(3, CalledCounter);
        }

        [TestMethod]
        public void NpcTimersRemovedOnDeath_RestartCurrentTimer()
        {
            player.Player.TimerRecastSetting = TimerRecast.RestartCurrentTimer;
            logParser.Push("You begin casting Dazzle.", DateTime.Now);
            logParser.Push("Orc centurion has been mesmerized.", DateTime.Now.AddSeconds(2.0));
            Assert.HasCount(1, spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").ToList());

            logParser.Push("You have slain Orc centurion!", DateTime.Now.AddSeconds(10.0));

            Assert.HasCount(0, spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").ToList());
        }

        [TestMethod]
        public void NpcTimersRemovedOnDeath_StartNewTimer()
        {
            player.Player.TimerRecastSetting = TimerRecast.StartNewTimer;
            logParser.Push("You begin casting Dazzle.", DateTime.Now);
            logParser.Push("Orc centurion has been mesmerized.", DateTime.Now.AddSeconds(2.0));
            Assert.HasCount(1, spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").ToList());

            logParser.Push("You have slain Orc centurion!", DateTime.Now.AddSeconds(10.0));

            Assert.HasCount(0, spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").ToList());
        }

        [TestMethod]
        public void NpcTimersOldestCopyRemovedOnDeath_StartNewTimer()
        {
            // two same-named mobs each mezzed, so the group holds two copies of the timer.
            // killing one should only remove the copy closest to expiring.
            player.Player.TimerRecastSetting = TimerRecast.StartNewTimer;
            logParser.Push("You begin casting Dazzle.", DateTime.Now);
            logParser.Push("Orc centurion has been mesmerized.", DateTime.Now.AddSeconds(2.0));
            logParser.Push("You begin casting Dazzle.", DateTime.Now.AddSeconds(10.0));
            logParser.Push("Orc centurion has been mesmerized.", DateTime.Now.AddSeconds(12.0));

            var timers = spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").Cast<SpellViewModel>().ToList();
            Assert.HasCount(2, timers);
            timers[0].TotalRemainingDuration = TimeSpan.FromSeconds(30);
            timers[1].TotalRemainingDuration = TimeSpan.FromSeconds(90);

            logParser.Push("You have slain Orc centurion!", DateTime.Now.AddSeconds(20.0));

            var remaining = spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").Cast<SpellViewModel>().ToList();
            Assert.HasCount(1, remaining);
            Assert.AreEqual(90.0, remaining[0].TotalRemainingDuration.TotalSeconds, .1);

            logParser.Push("You have slain Orc centurion!", DateTime.Now.AddSeconds(30.0));

            Assert.HasCount(0, spellWindowViewModel.SpellList.Where(a => a.GroupName == " Orc centurion").ToList());
        }

        [TestMethod]
        public void DeadTimerLingersTwoMinutesPastExpiration()
        {
            logParser.Push("You have slain a frost giant scout!", DateTime.Now);
            var timer = spellWindowViewModel.SpellList.OfType<TimerViewModel>().Single(a => a.Name == "--Dead-- a frost giant scout");
            timer.TotalRemainingDuration = TimeSpan.FromSeconds(1);

            spellWindowViewModel.UpdateSpells(31000);
            Assert.Contains(timer, spellWindowViewModel.SpellList);
            Assert.IsTrue(timer.IsExpired);
            Assert.AreEqual(0, timer.PercentLeft);
            Assert.AreEqual("-30s", timer.SecondsLeftPretty);

            spellWindowViewModel.UpdateSpells(60000);
            Assert.Contains(timer, spellWindowViewModel.SpellList);
            Assert.AreEqual("-1m 30s", timer.SecondsLeftPretty);

            spellWindowViewModel.UpdateSpells(30000);
            Assert.DoesNotContain(timer, spellWindowViewModel.SpellList);
        }

        private List<TimerViewModel> QuillmaneTimers => spellWindowViewModel.SpellList.OfType<TimerViewModel>().Where(a => a.Name == "Quillmane Timer").ToList();

        [TestMethod]
        [DataRow("You have slain a treant!")]
        [DataRow("a treant has been slain by Robobard!")]
        [DataRow("a treant died.")]
        [DataRow("You have slain Quillmane!")]
        [DataRow("You have slain a mob missing from the list!")]
        [DataRow(Exp)] // the slain message wasn't seen
        public void SouthKaranaKillStartsQuillmaneTimer(string line)
        {
            logParser.Push("You have entered Southern Plains of Karana.", DateTime.Now);
            logParser.Push(line, DateTime.Now);
            logParser.Push("Lilrez begins to cast a spell.", DateTime.Now);

            var timer = QuillmaneTimers.Single();
            Assert.AreEqual(CustomTimer.CustomerTime, timer.GroupName);
            Assert.AreEqual(78, timer.TotalDuration.TotalSeconds);
            Assert.AreEqual(78, timer.TotalRemainingDuration.TotalSeconds, 1);
        }

        [TestMethod]
        public void EverySouthKaranaKillStartsItsOwnQuillmaneTimer()
        {
            player.Player.Zone = "southkarana";
            logParser.Push("You have slain a treant!", DateTime.Now);
            logParser.Push(Faction1, DateTime.Now);
            logParser.Push(Exp, DateTime.Now);
            spellWindowViewModel.UpdateSpells(30000);
            logParser.Push("You have slain a treant!", DateTime.Now);
            logParser.Push("You have slain a lion!", DateTime.Now);

            CollectionAssert.AreEqual(new[] { 48.0, 78.0, 78.0 }, QuillmaneTimers.Select(a => a.TotalRemainingDuration.TotalSeconds).ToArray());

            spellWindowViewModel.UpdateSpells(48000);
            Assert.HasCount(2, QuillmaneTimers);
        }

        private const string LostTarget = "You have lost your target.";

        [TestMethod]
        [DataRow(1, LostTarget)]
        [DataRow(1, LostTarget, "You pierce a mist wolf for 25 points of damage.", "You have slain a mist wolf!")]
        [DataRow(1, LostTarget, "You slash an escaped Splitpaw gnoll for 36 points of damage.", "You have slain an escaped Splitpaw gnoll!", Faction1, Faction2, Exp)]
        [DataRow(1, LostTarget, "a mist wolf has been slain by Robobard!", Exp)]
        [DataRow(1, LostTarget, Faction1, Exp)] // the slain message wasn't seen
        [DataRow(2, LostTarget, "You have slain a mist wolf!", "You have slain a lion!")]
        [DataRow(2, LostTarget, "You have slain a mist wolf!", Exp, LostTarget, "You have slain a mist wolf!", Exp)]
        public void LosingYourTargetInSouthKaranaStartsOneQuillmaneTimerPerMob(int timers, params string[] lines)
        {
            player.Player.Zone = "southkarana";
            var time = new DateTime(2026, 12, 30, 17, 30, 1);
            foreach (var line in lines)
            {
                logParser.Push(line, time);
            }
            logParser.Push("Lilrez begins to cast a spell.", time.AddSeconds(10));

            Assert.HasCount(timers, QuillmaneTimers);
            Assert.IsTrue(QuillmaneTimers.All(a => a.TotalDuration.TotalSeconds == 78 && a.GroupName == CustomTimer.CustomerTime));
        }

        [TestMethod]
        public void KillLongAfterLosingYourTargetStartsItsOwnQuillmaneTimer()
        {
            player.Player.Zone = "southkarana";
            var time = new DateTime(2026, 12, 30, 17, 30, 1);
            logParser.Push(LostTarget, time);
            logParser.Push("You have slain a mist wolf!", time.AddSeconds(5));

            Assert.HasCount(2, QuillmaneTimers);
        }

        [TestMethod]
        [DataRow("northkarana", LostTarget)]
        [DataRow("southkarana", "Robobard has been slain by a treant!")]
        [DataRow("southkarana", "You have been slain by a treant!")]
        [DataRow("northkarana", "You have slain a treant!")]
        public void NoQuillmaneTimerForPlayerDeathsOrOtherZones(string zone, string line)
        {
            player.Player.Zone = zone;
            logParser.Push(line, DateTime.Now);
            logParser.Push("Lilrez begins to cast a spell.", DateTime.Now);

            Assert.IsEmpty(QuillmaneTimers);
        }

        [TestMethod]
        [DataRow(1, 0)]
        [DataRow(44, 0)]
        [DataRow(45, 1)]
        [DataRow(60, 1)]
        public void QuillmaneTimerNeedsLevel45(int level, int timers)
        {
            player.Player.Zone = "southkarana";
            player.Player.Level = level;
            var time = new DateTime(2026, 12, 30, 17, 30, 1);
            logParser.Push("You have slain a treant!", time);
            Assert.HasCount(timers, QuillmaneTimers);

            logParser.Push(LostTarget, time.AddSeconds(10));
            Assert.HasCount(timers * 2, QuillmaneTimers);
        }

        [TestMethod]
        public void SlainNeriakTest()
        {
            logEvents.ConfirmedDeathEvent += (a, e) =>
            {
                CalledCounter++;
            };
            logParser.Push("You crush Uglan for 19 points of damage.", DateTime.Now);
            logParser.Push("You have slain Uglan!", DateTime.Now);
            logParser.Push("Your faction standing with EldritchCollective got better.", DateTime.Now);
            logParser.Push("Your faction standing with KeepersoftheArt got better.", DateTime.Now);
            logParser.Push("Your faction standing with KingAythoxThex got better.", DateTime.Now);

            logParser.Push("Your faction standing with PrimordialMalice got better.", DateTime.Now);
            logParser.Push("Your faction standing with QueenCristanosThex got worse.", DateTime.Now);
            logParser.Push("Your faction standing with TheDead could not possibly get any worse.", DateTime.Now);
            logParser.Push("You gain party experience!!", DateTime.Now);
            logParser.Push("You fail to locate any food nearby.", DateTime.Now);
            Assert.AreEqual(1, CalledCounter);
        }

        private const string Scout = "You have slain a frost giant scout!";
        private const string Faction1 = "Your faction standing with ClawsofVeeshan got better.";
        private const string Faction2 = "Your faction standing with Kromrif got worse.";
        private const string Exp = "You gain experience!!";

        // The death timers left after the lines, and one more that has nothing to do with a kill.
        private string DeathTimers(params string[] lines)
        {
            foreach (var line in lines.Append("Lilrez begins to cast a spell."))
            {
                logParser.Push(line, DateTime.Now);
            }
            return string.Join(", ", spellWindowViewModel.SpellList.Where(a => a.Name.StartsWith("--Dead-- ")).Select(a => a.Name.Substring("--Dead-- ".Length)));
        }

        [TestMethod]
        [DataRow(Faction1, Faction2)]
        [DataRow(Exp)]
        [DataRow(Faction1, Faction2, Exp)]
        public void BackToBackKillsGiveOneTimerEach(params string[] messages)
        {
            var kill = messages.Prepend(Scout).ToArray();
            Assert.AreEqual("a frost giant scout, a frost giant scout_2, a frost giant scout_3", DeathTimers([.. kill, .. kill, .. kill]));
        }

        [TestMethod]
        public void BackToBackKillsWithTheSlainMessageLastGiveOneTimerEach()
        {
            Assert.AreEqual("a frost giant scout, a frost giant scout_2", DeathTimers(Faction1, Faction2, Exp, Scout, Faction1, Faction2, Exp, Scout));
        }

        [TestMethod]
        public void BackToBackKillsOfDifferentMobsGiveOneTimerEach()
        {
            Assert.AreEqual("a frost giant scout, a zol ghoul knight", DeathTimers(Scout, Faction1, Faction2, Exp, "You have slain a zol ghoul knight!", "Your faction standing with FrogloksofGuk got better.", Exp));
        }

        // Mobs that are too low level for the player give no experience, and many mobs change no faction.
        [TestMethod]
        public void KillsWithoutExperienceGiveOneTimerEach()
        {
            var lowLevel = "You have slain a skeleton!";
            Assert.AreEqual("a skeleton, a frost giant scout, a skeleton_2", DeathTimers(lowLevel, Scout, Exp, lowLevel));
            spellWindowViewModel.SpellList.Clear();
            Assert.AreEqual("a skeleton, a frost giant scout, a skeleton_3", DeathTimers(lowLevel, Faction1, Faction2, Scout, Faction1, Faction2, Exp, lowLevel, Faction1, Faction2));
        }

        [TestMethod]
        public void KillsTooFarAwayForASlainMessageGiveOneTimerEach()
        {
            Assert.AreEqual("a frost giant scout, Exp Slain, Exp Slain_2", DeathTimers(Scout, Faction1, Exp, Faction1, Exp, Faction1, Exp));
        }

        [TestMethod]
        public void PlayerDeathLeavesTheMessagesToTheMob()
        {
            var playerDeath = "Marantula has been slain by an ancient wyvern!";
            Assert.AreEqual("a frost giant scout", DeathTimers(Scout, playerDeath, Faction1, Faction2, Exp));
            Assert.AreEqual("a frost giant scout, Exp Slain", DeathTimers(Faction1, Faction2, Exp, playerDeath));
        }

        // An NPC that isn't in the NPC list gets no timer, but the messages are still its own.
        [TestMethod]
        [DataRow("Notlisted`Tae")]
        [DataRow("Adjutant Notlisted")]
        public void UnknownNpcKeepsItsMessages(string npc)
        {
            Assert.AreEqual("", DeathTimers($"{npc} has been slain by Robobard!", Faction1, Faction2, Exp));
        }

        // Taken from real log files, with other names for the players.
        private static IEnumerable<(string Kills, string Timers, string[] Lines)> RealKills =>
        [
            ("four at once, one faction", "a ravishing drolvarg, a ravishing drolvarg_2, a ravishing drolvarg_3, a ravishing drolvarg_4",
            [
                "You have slain a ravishing drolvarg!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
                "You have slain a ravishing drolvarg!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
                "You have slain a ravishing drolvarg!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
                "You have slain a ravishing drolvarg!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
            ]),
            ("two at once by someone in the group", "a ravishing drolvarg, a ravishing drolvarg_2",
            [
                "a ravishing drolvarg has been slain by Robobard!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
                "a ravishing drolvarg has been slain by Robobard!",
                "Your faction standing with PackofTomar could not possibly get any worse.",
            ]),
            ("three at once, only experience", "a Raptor, a Raptor_2, a Raptor_3",
            [
                "You have slain a Raptor!",
                "You gain experience!!",
                "a Raptor has been slain by Robobard!",
                "You gain experience!!",
                "a Raptor has been slain by Robobard!",
                "You gain experience!!",
            ]),
            ("four at once, no other messages", "greater spurbone, greater spurbone_2, greater spurbone_3, greater spurbone_4",
            [
                "greater spurbone has been slain by Robobard!",
                "greater spurbone has been slain by Robobard!",
                "greater spurbone has been slain by Robobard!",
                "greater spurbone has been slain by Robobard!",
            ]),
            ("one with all three messages", "sebilite juggernaut",
            [
                "You have slain sebilite juggernaut!",
                "Your faction standing with LegionofCabilis got better.",
                "Your faction standing with Trakanon could not possibly get any worse.",
                "You gain party experience!!",
            ]),
            ("one with five factions", "Renux Herkanor",
            [
                "Renux Herkanor has been slain by Robobard!",
                "Your faction standing with CircleofUnseenHands got worse.",
                "Your faction standing with CorruptQeynosGuards got worse.",
                "Your faction standing with GuardsofQeynos could not possibly get any better.",
                "Your faction standing with KaneBayle got worse.",
                "Your faction standing with MerchantsofQeynos could not possibly get any better.",
                "You gain party experience!!",
            ]),
            ("two too far away, factions and experience", "Exp Slain, Exp Slain_2",
            [
                "Your faction standing with DenizensofFear got worse.",
                "You gain party experience!!",
                "Your faction standing with DenizensofFear got worse.",
                "You gain party experience!!",
            ]),
            ("two too far away, only factions", "Faction Slain, Faction Slain_2",
            [
                "Your faction standing with ClawsofVeeshan got better.",
                "Your faction standing with Coldain could not possibly get any better.",
                "Your faction standing with Kromrif could not possibly get any worse.",
                "Your faction standing with Kromzek could not possibly get any worse.",
                "Your faction standing with ClawsofVeeshan got better.",
                "Your faction standing with Coldain could not possibly get any better.",
                "Your faction standing with Kromrif could not possibly get any worse.",
                "Your faction standing with Kromzek could not possibly get any worse.",
            ]),
            ("one with a one word name", "Rlinf`Tae",
            [
                "Rlinf`Tae has been slain by Robobard!",
                "Your faction standing with ClawsofVeeshan got worse.",
                "Your faction standing with GuardiansofVeeshan could not possibly get any worse.",
            ]),
            ("one with four factions", "Adjutant Pelurr",
            [
                "Adjutant Pelurr has been slain by Robobard!",
                "Your faction standing with ClawsofVeeshan got better.",
                "Your faction standing with Coldain got better.",
                "Your faction standing with Kromrif could not possibly get any worse.",
                "Your faction standing with Kromzek got worse.",
            ]),
        ];

        [TestMethod]
        [DynamicData(nameof(RealKills))]
        public void RealKillsGiveOneTimerEach(string kills, string timers, string[] lines)
        {
            Assert.AreEqual(timers, DeathTimers(lines), kills);
        }
    }
}

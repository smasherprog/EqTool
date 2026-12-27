using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class DisciplineTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly EQSpells spells;

        // Every P99 discipline as p99.funcamp.net lists it: the level each class gets it at, and its
        // base reuse in minutes.
        private static readonly (string Name, int BaseReuseMinutes, (PlayerClasses Class, int Level)[] Levels)[] Funcamp =
        {
            ("Resistant Discipline", 60, new[] { (PlayerClasses.Warrior, 30), (PlayerClasses.Monk, 30), (PlayerClasses.Rogue, 30), (PlayerClasses.Paladin, 51), (PlayerClasses.ShadowKnight, 51), (PlayerClasses.Ranger, 51), (PlayerClasses.Bard, 51) }),
            ("Fearless Discipline", 60, new[] { (PlayerClasses.Warrior, 40), (PlayerClasses.Monk, 40), (PlayerClasses.Rogue, 40), (PlayerClasses.Paladin, 54), (PlayerClasses.ShadowKnight, 54), (PlayerClasses.Ranger, 54), (PlayerClasses.Bard, 54) }),
            ("Evasive Discipline", 15, new[] { (PlayerClasses.Warrior, 52) }),
            ("Charge Discipline", 30, new[] { (PlayerClasses.Warrior, 53) }),
            ("Mighty Strike Discipline", 60, new[] { (PlayerClasses.Warrior, 54) }),
            ("Defensive Discipline", 15, new[] { (PlayerClasses.Warrior, 55) }),
            ("Furious Discipline", 60, new[] { (PlayerClasses.Warrior, 56) }),
            ("Precision Discipline", 30, new[] { (PlayerClasses.Warrior, 57) }),
            ("Fellstrike Discipline", 30, new[] { (PlayerClasses.Warrior, 58) }),
            ("Fortitude Discipline", 60, new[] { (PlayerClasses.Warrior, 59) }),
            ("Aggressive Discipline", 27, new[] { (PlayerClasses.Warrior, 60) }),
            ("Stonestance Discipline", 12, new[] { (PlayerClasses.Monk, 51) }),
            ("Thunderkick Discipline", 9, new[] { (PlayerClasses.Monk, 52) }),
            ("Whirlwind Discipline", 60, new[] { (PlayerClasses.Monk, 53) }),
            ("Voiddance Discipline", 60, new[] { (PlayerClasses.Monk, 54) }),
            ("Innerflame Discipline", 30, new[] { (PlayerClasses.Monk, 56) }),
            ("Hundred Fists Discipline", 30, new[] { (PlayerClasses.Monk, 57) }),
            ("Silentfist Discipline", 9, new[] { (PlayerClasses.Monk, 59) }),
            ("Ashenhand Discipline", 72, new[] { (PlayerClasses.Monk, 60) }),
            ("Counterattack Discipline", 60, new[] { (PlayerClasses.Rogue, 53) }),
            ("Deadeye Discipline", 30, new[] { (PlayerClasses.Rogue, 54) }),
            ("Nimble Discipline", 30, new[] { (PlayerClasses.Rogue, 55) }),
            ("Kinesthetics Discipline", 30, new[] { (PlayerClasses.Rogue, 57) }),
            ("Blinding Speed Discipline", 30, new[] { (PlayerClasses.Rogue, 58) }),
            ("Duelist Discipline", 30, new[] { (PlayerClasses.Rogue, 59) }),
            ("Holyforge Discipline", 72, new[] { (PlayerClasses.Paladin, 55) }),
            ("Sanctification Discipline", 72, new[] { (PlayerClasses.Paladin, 60) }),
            ("Unholy Aura Discipline", 72, new[] { (PlayerClasses.ShadowKnight, 55) }),
            ("Leechcurse Discipline", 72, new[] { (PlayerClasses.ShadowKnight, 60) }),
            ("Trueshot Discipline", 72, new[] { (PlayerClasses.Ranger, 55) }),
            ("Weapon Shield Discipline", 72, new[] { (PlayerClasses.Ranger, 60) }),
            ("Deftdance Discipline", 72, new[] { (PlayerClasses.Bard, 55) }),
            ("Puretone Discipline", 72, new[] { (PlayerClasses.Bard, 60) }),
        };

        public DisciplineTests()
        {
            logParser = container.Resolve<LogParser>();
            spellWindowViewModel = container.Resolve<SpellWindowViewModel>();
            spells = container.Resolve<EQSpells>();
        }

        private Spell Discipline(string name)
        {
            return spells.YouCastSpells[name].First();
        }

        private SpellViewModel Cooldown(string name)
        {
            return spellWindowViewModel.SpellList.OfType<SpellViewModel>().Single(a => a.Name == name + " Cooldown");
        }

        private DisciplineTimerViewModel Active => spellWindowViewModel.SpellList.OfType<DisciplineTimerViewModel>().Single();

        // The spell file supplies the class levels and base reuse; they must be P99's.
        [TestMethod]
        public void SpellFileLevelsAndReuseMatchFuncamp()
        {
            Assert.HasCount(33, Funcamp);
            foreach (var (name, baseReuseMinutes, levels) in Funcamp)
            {
                Assert.IsTrue(P99Disciplines.IsDiscipline(name), $"{name} should be a P99 discipline.");
                var expected = levels.ToDictionary(a => a.Class, a => a.Level);
                var actual = P99Disciplines.Levels(spells, name);
                CollectionAssert.AreEquivalent(expected.ToList(), actual.ToList(), $"{name} class levels.");
                Assert.AreEqual(baseReuseMinutes, TimeSpan.FromMilliseconds(Discipline(name).recastTime).TotalMinutes, $"{name} base reuse.");
            }
        }

        // The spell file also has later disciplines, and a non-discipline spell named like one.
        [TestMethod]
        public void LaterDisciplinesAreNotP99()
        {
            foreach (var name in new[] { "Healing Will Discipline", "Focused Will Discipline", "Stonewall Discipline", "Planeswalk Discipline", "Spiritual Discipline" })
            {
                Assert.IsFalse(P99Disciplines.IsDiscipline(name), $"{name} is not a P99 discipline.");
            }
        }

        // A minute off the reuse for every level past the one it's obtained at, down to 4 minutes.
        [TestMethod]
        public void ReuseDropsAMinutePerLevelDownToFourMinutes()
        {
            void AssertReuse(string name, int obtained, int level, int minutes)
            {
                Assert.AreEqual(minutes, P99Disciplines.Reuse(Discipline(name), obtained, level).TotalMinutes, $"{name} at level {level}.");
            }

            AssertReuse("Evasive Discipline", 52, 52, 15);
            AssertReuse("Evasive Discipline", 52, 56, 11);
            AssertReuse("Evasive Discipline", 52, 60, 7);
            AssertReuse("Defensive Discipline", 55, 60, 10);
            AssertReuse("Precision Discipline", 57, 60, 27);
            AssertReuse("Furious Discipline", 56, 60, 56);
            AssertReuse("Aggressive Discipline", 60, 60, 27);
            AssertReuse("Stonestance Discipline", 51, 51, 12);
            AssertReuse("Stonestance Discipline", 51, 60, 4);
            AssertReuse("Thunderkick Discipline", 52, 60, 4);
            AssertReuse("Voiddance Discipline", 54, 60, 54);
            AssertReuse("Innerflame Discipline", 56, 60, 26);
            AssertReuse("Silentfist Discipline", 59, 60, 8);
            AssertReuse("Nimble Discipline", 55, 60, 25);
            AssertReuse("Duelist Discipline", 59, 60, 29);
            AssertReuse("Holyforge Discipline", 55, 60, 67);
            AssertReuse("Deftdance Discipline", 55, 60, 67);
            AssertReuse("Puretone Discipline", 60, 60, 72);
            AssertReuse("Resistant Discipline", 51, 60, 51);
            AssertReuse("Resistant Discipline", 30, 60, 30);
            AssertReuse("Evasive Discipline", 52, 40, 15);
        }

        [TestMethod]
        public void YourDisciplineDetectsClassAndLevel()
        {
            player.Player.PlayerClass = null;
            player.Player.Level = 1;
            logParser.Push("You become untouchable.", DateTime.Now);

            Assert.AreEqual(PlayerClasses.Monk, player.Player.PlayerClass);
            Assert.AreEqual(54, player.Player.Level);
        }

        [TestMethod]
        public void YourWarriorDisciplineDetectsClassAndLevel()
        {
            player.Player.PlayerClass = null;
            player.Player.Level = 1;
            logParser.Push("You assume an evasive fighting style.", DateTime.Now);

            Assert.AreEqual(PlayerClasses.Warrior, player.Player.PlayerClass);
            Assert.AreEqual(52, player.Player.Level);
        }

        // Resistant comes at 30 for pure melee and 51 for hybrids, so it can't name the class.
        [TestMethod]
        public void SharedDisciplineUsesYourClassForLevel()
        {
            player.Player.PlayerClass = PlayerClasses.Paladin;
            player.Player.Level = 1;
            logParser.Push("You channel your will into magical resistance.", DateTime.Now);

            Assert.AreEqual(PlayerClasses.Paladin, player.Player.PlayerClass);
            Assert.AreEqual(51, player.Player.Level);
        }

        [TestMethod]
        public void SharedDisciplineWithUnknownClassUsesTheLowestLevel()
        {
            player.Player.PlayerClass = null;
            player.Player.Level = 1;
            logParser.Push("You channel your will into magical resistance.", DateTime.Now);

            Assert.IsNull(player.Player.PlayerClass, "Resistant doesn't name a class.");
            Assert.AreEqual(30, player.Player.Level);
        }

        [TestMethod]
        public void DisciplineNeverLowersYourLevel()
        {
            player.Player.PlayerClass = PlayerClasses.Monk;
            player.Player.Level = 60;
            logParser.Push("Your body becomes one with the earth.", DateTime.Now);

            Assert.AreEqual(60, player.Player.Level);
        }

        [TestMethod]
        public void AnothersDisciplineDoesNotChangeYou()
        {
            player.Player.PlayerClass = null;
            player.Player.Level = 1;
            logParser.Push("jobob assumes an evasive fighting style.", DateTime.Now);

            Assert.IsNull(player.Player.PlayerClass);
            Assert.AreEqual(1, player.Player.Level);
        }

        [TestMethod]
        public void YourCooldownUsesYourLevel()
        {
            player.Player.PlayerClass = PlayerClasses.Warrior;
            player.Player.Level = 60;
            logParser.Push("You assume an evasive fighting style.", DateTime.Now);

            Assert.AreEqual(7, Cooldown("Evasive Discipline").TotalDuration.TotalMinutes);
            Assert.AreEqual(3, Active.TotalDuration.TotalMinutes);
        }

        // Your own level has nothing to do with someone else's cooldown; an unknown level is taken as 60.
        [TestMethod]
        public void AnothersCooldownAssumesLevelSixtyWhenUnknown()
        {
            player.Player.PlayerClass = PlayerClasses.Cleric;
            player.Player.Level = 54;
            logParser.Push("jobob assumes an evasive fighting style.", DateTime.Now);

            Assert.AreEqual(7, Cooldown("Evasive Discipline").TotalDuration.TotalMinutes);
        }

        [TestMethod]
        public void StonestanceCooldownBottomsOutAtFourMinutes()
        {
            player.Player.PlayerClass = PlayerClasses.Monk;
            player.Player.Level = 60;
            logParser.Push("Your body becomes one with the earth.", DateTime.Now);

            Assert.AreEqual(4, Cooldown("Stonestance Discipline").TotalDuration.TotalMinutes);
            Assert.AreEqual(12, Active.TotalDuration.TotalSeconds);
        }

        // Holyforge lasts 5 minutes on P99 (the spell file's first entry still has the old 2).
        [TestMethod]
        public void HolyforgeUsesTheP99DurationAndCooldown()
        {
            player.Player.PlayerClass = PlayerClasses.Paladin;
            player.Player.Level = 60;
            logParser.Push("Your weapon is bathed in a holy light.", DateTime.Now);

            Assert.AreEqual(5, Active.TotalDuration.TotalMinutes);
            Assert.AreEqual(67, Cooldown("Holyforge Discipline").TotalDuration.TotalMinutes);
        }

        // Each of your disciplines starts an overlay countdown bar, named for it, as long as it lasts.
        [TestMethod]
        public void EveryDisciplineYouUseStartsAnOverlayCountdown()
        {
            var bars = new List<TimerBarEvent>();
            container.Resolve<LogEvents>().TimerBarEvent += (s, e) => bars.Add(e);

            var failures = new List<string>();
            foreach (var (name, _, levels) in Funcamp)
            {
                bars.Clear();
                player.Player.PlayerClass = levels[0].Class;
                player.Player.Level = 60;
                var spell = Discipline(name);
                // the log shows these two with "..", as the spell file has them
                var line = name == "Defensive Discipline" || name == "Puretone Discipline" ? spell.cast_on_you + "." : spell.cast_on_you;
                logParser.Push(line, DateTime.Now);

                var expected = P99Disciplines.Duration(name) ?? TimeSpan.FromSeconds(SpellDurations.GetDuration_inSeconds(spell, levels[0].Class, 60));
                var bar = bars.SingleOrDefault(a => a.Name == name);
                if (bar == null)
                {
                    failures.Add($"{name}: no bar for '{line}'" + (bars.Any() ? $" (got {string.Join(", ", bars.Select(a => a.Name))})" : string.Empty));
                }
                else if (bar.TotalSeconds != (int)expected.TotalSeconds)
                {
                    failures.Add($"{name}: {bar.TotalSeconds}s, expected {expected.TotalSeconds}s");
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // Another player's discipline gets a timer in the spells window, but no overlay bar.
        [TestMethod]
        public void AnothersDisciplineHasNoOverlayCountdown()
        {
            var bars = new List<TimerBarEvent>();
            container.Resolve<LogEvents>().TimerBarEvent += (s, e) => bars.Add(e);
            player.Player.PlayerClass = PlayerClasses.Cleric;
            player.Player.Level = 60;
            logParser.Push("jobob assumes an evasive fighting style.", DateTime.Now);

            Assert.AreEqual("Evasive Discipline (jobob)", Active.Name);
            Assert.IsEmpty(bars);
        }

        [TestMethod]
        [DataRow("6 minutes 05 seconds", 365)]
        [DataRow("1 minute 1 second", 61)]
        [DataRow("45 seconds", 45)]
        [DataRow("6 minutes", 360)]
        public void NewDisciplineMessageShowsACooldown(string time, int seconds)
        {
            logParser.Push($"You can use a new discipline in {time}.", DateTime.Now);

            var timer = spellWindowViewModel.SpellList.OfType<TimerViewModel>().Single(a => a.Name == "Discipline Cooldown");
            Assert.AreEqual(EQSpells.SpaceYou, timer.GroupName);
            Assert.AreEqual(seconds, timer.TotalRemainingDuration.TotalSeconds);
        }

        // Changing characters removes your discipline timers, and only your spells are saved.
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ChangingCharactersRemovesAndDoesNotSaveDisciplines(bool camped)
        {
            player.Player.PlayerClass = PlayerClasses.Warrior;
            player.Player.Level = 60;
            var logEvents = container.Resolve<LogEvents>();
            logParser.Push("You can use a new discipline in 6 minutes 05 seconds.", DateTime.Now);
            logParser.Push("You can use the ability Defensive Discipline again in 8 minute(s) 0 seconds.", DateTime.Now);
            logParser.Push("You assume an evasive fighting style.", DateTime.Now);
            spellWindowViewModel.TryAdd(new SpellViewModel
            {
                Name = "Aegolism",
                GroupName = EQSpells.SpaceYou,
                TotalDuration = TimeSpan.FromHours(1),
                TotalRemainingDuration = TimeSpan.FromHours(1)
            });
            Assert.AreEqual(4, spellWindowViewModel.SpellList.Count(a => a.Name.Contains("Discipline")));

            if (camped)
            {
                logEvents.Handle(new CampEvent { TimeStamp = DateTime.Now, IsTest = false });
            }
            else
            {
                logEvents.Handle(new BeforePlayerChangedEvent { TimeStamp = DateTime.Now, IsTest = false });
            }

            Assert.IsFalse(spellWindowViewModel.SpellList.Any(a => a.Name.Contains("Discipline")));
            CollectionAssert.AreEqual(new[] { "Aegolism" }, player.Player.YouSpells.Select(a => a.Name).ToList());
        }

        [TestMethod]
        public void NamedCooldownMessageCorrectsThatDisciplinesRow()
        {
            player.Player.PlayerClass = PlayerClasses.Warrior;
            player.Player.Level = 60;
            logParser.Push("You assume an evasive fighting style.", DateTime.Now);
            logParser.Push("You can use the ability Evasive Discipline again in 5 minute(s) 30 seconds.", DateTime.Now);

            Assert.AreEqual(330, Cooldown("Evasive Discipline").TotalRemainingDuration.TotalSeconds);
            Assert.AreEqual(1, spellWindowViewModel.SpellList.Count(a => a.Name == "Evasive Discipline Cooldown"));
        }

        [TestMethod]
        public void NewDisciplineMessageCorrectsYourRunningCooldown()
        {
            player.Player.PlayerClass = PlayerClasses.Warrior;
            player.Player.Level = 60;
            logParser.Push("You assume an evasive fighting style.", DateTime.Now);
            logParser.Push("You can use a new discipline in 6 minutes 05 seconds.", DateTime.Now);

            var cooldown = Cooldown("Evasive Discipline");
            Assert.AreEqual(365, cooldown.TotalRemainingDuration.TotalSeconds);
            Assert.AreEqual(7, cooldown.TotalDuration.TotalMinutes);
            Assert.IsFalse(spellWindowViewModel.SpellList.Any(a => a.Name == "Discipline Cooldown"));
        }

        [TestMethod]
        public void NewDisciplineMessageLeavesAnothersCooldownAlone()
        {
            player.Player.PlayerClass = PlayerClasses.Monk;
            player.Player.Level = 60;
            logParser.Push("jobob assumes an evasive fighting style.", DateTime.Now);
            logParser.Push("You can use a new discipline in 2 minutes 05 seconds.", DateTime.Now);

            Assert.AreEqual(7, Cooldown("Evasive Discipline").TotalRemainingDuration.TotalMinutes);
            Assert.IsTrue(spellWindowViewModel.SpellList.Any(a => a.Name == "Discipline Cooldown"));
        }

        // Resistant lasts 5 minutes on P99; the spell file's first entry still has the old 1 minute.
        [TestMethod]
        public void ResistantUsesTheP99Duration()
        {
            player.Player.PlayerClass = PlayerClasses.Rogue;
            player.Player.Level = 60;
            logParser.Push("You channel your will into magical resistance.", DateTime.Now);

            Assert.AreEqual(5, Active.TotalDuration.TotalMinutes);
            Assert.AreEqual(30, Cooldown("Resistant Discipline").TotalDuration.TotalMinutes);
        }
    }
}

using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Parsing;
using EQTool.ViewModels;
using EQTool.ViewModels.MobInfoComponents;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class DamageParserTests : BaseTestClass
    {
        private readonly DamageParser parser;
        public DamageParserTests()
        {
            parser = container.Resolve<DamageParser>();
        }

        [TestMethod]
        public void DamageLogParser_EatingDpsParseTest()
        {
            var now = DateTime.Now;
            var message = "Vebanab slices a willowisp for 56 points of damage.";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("Vebanab", match.AttackerName);
            Assert.AreEqual("slices", match.DamageType);
            Assert.AreEqual("a willowisp", match.TargetName);
            Assert.AreEqual(56, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_GuildChatIsNotDamage()
        {
            var match = parser.Match("Soandso tells the guild, 'Trakanon hits Tank for 900 points of damage.'", DateTime.Now, 0, false);

            Assert.IsNull(match);
        }

        [TestMethod]
        public void DamageLogParser_NonMelleTest()
        {
            var now = DateTime.Now;
            var message = "Ratman Rager was hit by non-melee for 45 points of damage.";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("You", match.AttackerName);
            Assert.AreEqual("non-melee", match.DamageType);
            Assert.AreEqual("Ratman Rager", match.TargetName);
            Assert.AreEqual(45, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_EatingDpsParseTest1()
        {
            var now = DateTime.Now;
            var message = "a willowisp slices Vebanab for 56 points of damage.";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("a willowisp", match.AttackerName);
            Assert.AreEqual("slices", match.DamageType);
            Assert.AreEqual("Vebanab", match.TargetName);
            Assert.AreEqual(56, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_EatingDpsParseTestYou()
        {
            var now = DateTime.Now;
            var message = "You crush a shadowed man for 1 point of damage.";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("You", match.AttackerName);
            Assert.AreEqual("crush", match.DamageType);
            Assert.AreEqual("a shadowed man", match.TargetName);
            Assert.AreEqual(1, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_EatingDpsParseTestYouGetHit()
        {
            var now = DateTime.Now;
            var message = "Guard Valon bashes YOU for 12 points of damage.";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("Guard Valon", match.AttackerName);
            Assert.AreEqual("bashes", match.DamageType);
            Assert.AreEqual("YOU", match.TargetName);
            Assert.AreEqual(12, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_EatingDpsParseTestMiss()
        {
            var now = DateTime.Now;
            var message = "You try to pierce an Iksar outcast, but miss!";
            var match = parser.Match(message, now, 0, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("You", match.AttackerName);
            Assert.AreEqual("pierce", match.DamageType);
            Assert.AreEqual("an Iksar outcast", match.TargetName);
            Assert.AreEqual(0, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
        }

        [TestMethod]
        public void DamageLogParser_YouHit()
        {
            //You crush a giant wasp drone for 12 points of damage.
            var now = DateTime.Now;
            var message = "You crush a giant wasp drone for 12 points of damage.";
            var lineCount = 101;
            var match = parser.Match(message, now, lineCount, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("You", match.AttackerName);
            Assert.AreEqual("crush", match.DamageType);
            Assert.AreEqual("a giant wasp drone", match.TargetName);
            Assert.AreEqual(12, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
            Assert.AreEqual(lineCount, match.LineCounter);

        }

        [TestMethod]
        public void DamageLogParser_YouMiss()
        {
            //You try to pierce a lava basilisk, but miss!
            //You try to crush spectral keeper, but spectral keeper's magical skin absorbs the blow!
            //You try to crush a froglok fisherman, but a froglok fisherman dodges!
            //You try to slash an elephant, but an elephant parries!
            //You try to pierce a tar goo, but a tar goo ripostes!
            //You try to pierce an earth elemental, but an earth elemental is INVULNERABLE!
            var now = DateTime.Now;
            var message = "You try to pierce an earth elemental, but an earth elemental is INVULNERABLE!";
            var lineCount = 101;
            var match = parser.Match(message, now, lineCount, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("You", match.AttackerName);
            Assert.AreEqual("pierce", match.DamageType);
            Assert.AreEqual("an earth elemental", match.TargetName);
            Assert.AreEqual(0, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
            Assert.AreEqual(lineCount, match.LineCounter);
        }

        [TestMethod]
        public void DamageLogParser_OthersHit()
        {
            //Giber slashes rogue clockwork for 13 points of damage.
            var now = DateTime.Now;
            var message = "Giber slashes rogue clockwork for 13 points of damage.";
            var lineCount = 101;
            var match = parser.Match(message, now, lineCount, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("Giber", match.AttackerName);
            Assert.AreEqual("slashes", match.DamageType);
            Assert.AreEqual("rogue clockwork", match.TargetName);
            Assert.AreEqual(13, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
            Assert.AreEqual(lineCount, match.LineCounter);
        }

        [TestMethod]
        public void DamageLogParser_OthersMiss()
        {
            //A greater dark bone tries to hit Lazyboi, but misses!
            //Froglok krup knight tries to crush YOU, but YOUR magical skin absorbs the blow!
            //An undead oblation tries to hit Briton, but Briton's magical skin absorbs the blow!
            //A carrion ghoul tries to hit Slowmow, but Slowmow dodges!
            //A skeletal monk tries to hit Rellikcam, but Rellikcam parries!
            //A dusty werebat tries to hit Aleseeker, but Aleseeker ripostes!
            //A crimson claw hatchling tries to hit Frigs, but Frigs is INVULNERABLE!
            var now = DateTime.Now;
            var message = "A greater dark bone tries to hit Lazyboi, but misses!";
            var lineCount = 101;
            var match = parser.Match(message, now, lineCount, false);

            Assert.IsNotNull(match);
            Assert.AreEqual("A greater dark bone", match.AttackerName);
            Assert.AreEqual("hit", match.DamageType);
            Assert.AreEqual("Lazyboi", match.TargetName);
            Assert.AreEqual(0, match.DamageDone);
            Assert.AreEqual(now, match.TimeStamp);
            Assert.AreEqual(message, match.Line);
            Assert.AreEqual(lineCount, match.LineCounter);
        }

        [TestMethod]
        public void TestDPS()
        {
            var entity = new EntittyDPS()
            {
                StartTime = DateTime.Now.AddSeconds(-20)
            };
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-20)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-5)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-4)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-3)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-2)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(-1)
            });
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 1,
                TimeStamp = DateTime.Now.AddSeconds(10)
            });
            entity.UpdateDps();
            Assert.AreEqual(6, entity.TrailingDamage);
            Assert.AreEqual(7, entity.TotalDamage);
        }

        [TestMethod]
        public void TestDPS2()
        {
            var entity = new EntittyDPS()
            {
                StartTime = DateTime.Now.AddSeconds(-20)
            };
            entity.AddDamage(new EntittyDPS.DamagePerTime
            {
                Damage = 44,
                TimeStamp = DateTime.Now.AddSeconds(-1)
            });

            entity.UpdateDps();
            Assert.AreEqual(44, entity.TrailingDamage);
            Assert.AreEqual(44, entity.TotalDamage);
        }

        [TestMethod]
        public void TestDPS3()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var now = DateTime.Now.AddSeconds(-1);
            var line = "some line";

            vm.TryAdd(new DamageEvent
            {
                Line = line,
                TimeStamp = now,
                AttackerName = string.Empty,
                DamageType = "bash",
                DamageDone = 44,
                TargetName = "Test",
                LineCounter = 0,
                IsTest = false
            });

            var entity = vm.EntityList.FirstOrDefault();
            Assert.AreEqual(44, entity.TrailingDamage);
            Assert.AreEqual(44, entity.TotalDamage);
            Assert.AreEqual(44, entity.HighestHit);
        }

        [TestMethod]
        public void TrailingDamage_IncludesFirstHit()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var now = DateTime.Now;
            vm.TryAdd(new DamageEvent { TimeStamp = now.AddSeconds(-3), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 100, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = now.AddSeconds(-1), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 20, IsTest = false });

            var entity = vm.EntityList.Single();
            entity.UpdateDps();
            Assert.AreEqual(120, entity.TrailingDamage);
            Assert.AreEqual(10, entity.DPS);
            Assert.AreEqual(120, entity.TotalDamage);
            Assert.AreEqual(100, entity.HighestHit);
        }

        [TestMethod]
        public void MobLevel_ReachesTargetRowsDespiteCapitalization()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var d = DateTime.Now.AddSeconds(-2);
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "Bdain", TargetName = "an ancient shard wyvern", DamageType = "slashes", DamageDone = 122, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "An ancient shard wyvern", TargetName = "Huntor", DamageType = "hits", DamageDone = 332, LevelGuess = 60, IsTest = false });

            var bdainRow = vm.EntityList.Single(a => a.SourceName == "Bdain");
            Assert.AreEqual(60, bdainRow.TargetLevel);
        }

        [TestMethod]
        public void MobLevel_CharmedPetAndMobKeepTheirOwnLevels()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var d = DateTime.Now.AddSeconds(-2);
            // a charmed pet (an NPC) fighting a mob: each one's level guess comes from its own hits
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "a gnoll pup", TargetName = "an orc pawn", DamageType = "hits", DamageDone = 20, LevelGuess = 10, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "An orc pawn", TargetName = "a gnoll pup", DamageType = "hits", DamageDone = 40, LevelGuess = 20, IsTest = false });

            var petRow = vm.EntityList.Single(a => a.SourceName == "a gnoll pup");
            Assert.AreEqual(10, petRow.SourceLevel);
            Assert.AreEqual(20, petRow.TargetLevel);

            var mobRow = vm.EntityList.Single(a => a.SourceName == "An orc pawn");
            Assert.AreEqual(20, mobRow.SourceLevel);
            Assert.AreEqual(10, mobRow.TargetLevel);
        }

        [TestMethod]
        public void MobLevel_NewRowStartsWithTheTargetsKnownLevel()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var d = DateTime.Now.AddSeconds(-2);
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "An ancient shard wyvern", TargetName = "Huntor", DamageType = "hits", DamageDone = 332, LevelGuess = 60, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = d, AttackerName = "You", TargetName = "an ancient shard wyvern", DamageType = "hit", DamageDone = 50, IsTest = false });

            var yourRow = vm.EntityList.Single(a => a.SourceName == "You");
            Assert.AreEqual(60, yourRow.TargetLevel);
        }

        [TestMethod]
        public void FightSummary_UsesCurrentTotals()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var start = DateTime.Now.AddSeconds(-30);
            vm.TryAdd(new DamageEvent { TimeStamp = start, AttackerName = "You", TargetName = "Trakanon", DamageType = "hit", DamageDone = 300, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = start.AddSeconds(9), AttackerName = "You", TargetName = "Trakanon", DamageType = "hit", DamageDone = 300, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = start, AttackerName = "Bdain", TargetName = "Trakanon", DamageType = "slashes", DamageDone = 400, IsTest = false });
            // the once-a-second update ran before the killing blow
            vm.UpdateDPS();
            vm.TryAdd(new DamageEvent { TimeStamp = start.AddSeconds(9), AttackerName = "Bdain", TargetName = "Trakanon", DamageType = "slashes", DamageDone = 1000, IsTest = false });

            Assert.AreEqual("Fight Details: Trakanon Dmg: 2000    Bdain 70% DPS:140 DMG:1400 / You 30% DPS:60 DMG:600", vm.FightSummary("Trakanon"));
        }

        [TestMethod]
        public void TargetDied_UsesKillTimeFromLog()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var start = DateTime.Now.AddMinutes(-5);
            vm.TryAdd(new DamageEvent { TimeStamp = start, AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 300, IsTest = false });
            vm.TargetDied("a gnoll", start.AddSeconds(30));

            var row = vm.EntityList.Single();
            Assert.AreEqual(start.AddSeconds(30), row.DeathTime);
        }

        [TestMethod]
        public void FightLength_StopsAtLastHit()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            // a fight that ended five minutes ago: the clock must not keep running to now
            var start = DateTime.Now.AddMinutes(-5);
            for (var s = 0; s < 30; s++)
            {
                vm.TryAdd(new DamageEvent { TimeStamp = start.AddSeconds(s), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 20, IsTest = false });
            }

            var row = vm.EntityList.Single();
            Assert.AreEqual(30, row.TotalSeconds);
            Assert.AreEqual(20, row.TotalDPS);
        }

        [TestMethod]
        public void FightLength_StopsAtYourLastHitNotTheKill()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            var start = DateTime.Now.AddMinutes(-5);
            vm.TryAdd(new DamageEvent { TimeStamp = start, AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 100, IsTest = false });
            vm.TryAdd(new DamageEvent { TimeStamp = start.AddSeconds(9), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 100, IsTest = false });
            // you switched targets; someone else finished it a minute later
            vm.TargetDied("a gnoll", start.AddSeconds(60));

            var row = vm.EntityList.Single();
            Assert.AreEqual(10, row.TotalSeconds);
            Assert.AreEqual(20, row.TotalDPS);
        }

        [TestMethod]
        public void FightLength_SingleHitIsOneSecond()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            vm.TryAdd(new DamageEvent { TimeStamp = DateTime.Now.AddMinutes(-5), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 150, IsTest = false });

            var row = vm.EntityList.Single();
            Assert.AreEqual(1, row.TotalSeconds);
            Assert.AreEqual(150, row.TotalDPS);
        }

        [TestMethod]
        public void TrailingDamage_SingleOldHitDropsOut()
        {
            var vm = container.Resolve<DPSWindowViewModel>();
            vm.TryAdd(new DamageEvent { TimeStamp = DateTime.Now.AddSeconds(-30), AttackerName = "You", TargetName = "a gnoll", DamageType = "hit", DamageDone = 500, IsTest = false });

            var entity = vm.EntityList.Single();
            entity.UpdateDps();
            Assert.AreEqual(0, entity.TrailingDamage);
            Assert.AreEqual(0, entity.DPS);
            Assert.AreEqual(500, entity.TotalDamage);
        }

        [TestMethod]
        public void TestDPSColors()
        {
            var r = new EntittyDPS
            {
                TotalDamage = 100,
                TargetTotalDamage = 1000
            };

            Assert.AreEqual(10, r.PercentOfTotalDamage);
        }

        [TestMethod]
        public void TestLevelDetectionThroughBackstabNullCheck()
        {
            var message = "You backstab a willowisp for 56 points of damage.";
            _ = parser.Match(message, DateTime.Now, 0, false);
        }

        [TestMethod]
        public void TestGuildChatCopyAndPaste()
        {
            var message = "vasanle tells the guild, '[Sun Jul 10 21:05:30 2022] pigy was hit by non-melee for 1500 points of damage.  [Sun Jul 10 21:05:30 2022] pigy staggers.'";
            var match = parser.Match(message, DateTime.Now, 0, false);
            Assert.IsNull(match);
        }

        [TestMethod]
        public void BowDoubleDamage_NonMeleeEchoIsNotCounted()
        {
            var d = new DateTime(2026, 11, 28, 10, 8, 53);
            Assert.IsNull(parser.Match("Your bow shot did double dmg.", d, 0, false));
            Assert.IsNull(parser.Match("Sontalak was hit by non-melee for 48 points of damage.", d, 1, false));

            var hit = parser.Match("You hit Sontalak for 48 points of damage.", d, 2, false);
            Assert.IsNotNull(hit);
            Assert.AreEqual("You", hit.AttackerName);
            Assert.AreEqual("Sontalak", hit.TargetName);
            Assert.AreEqual(48, hit.DamageDone);
        }

        [TestMethod]
        public void BowDoubleDamage_OnlySkipsOneNonMeleeLine()
        {
            var d = new DateTime(2026, 11, 28, 10, 8, 53);
            _ = parser.Match("Your bow shot did double dmg.", d, 0, false);
            Assert.IsNull(parser.Match("Sontalak was hit by non-melee for 48 points of damage.", d, 1, false));
            _ = parser.Match("You hit Sontalak for 48 points of damage.", d, 2, false);

            var proc = parser.Match("Sontalak was hit by non-melee for 30 points of damage.", d, 3, false);
            Assert.IsNotNull(proc);
            Assert.AreEqual(30, proc.DamageDone);
        }

        [TestMethod]
        public void BowDoubleDamage_StaleMessageDoesNotSkipLaterNonMelee()
        {
            var d = new DateTime(2026, 11, 28, 10, 8, 53);
            _ = parser.Match("Your bow shot did double dmg.", d, 0, false);

            var later = parser.Match("Sontalak was hit by non-melee for 30 points of damage.", d.AddSeconds(5), 1, false);
            Assert.IsNotNull(later);
            Assert.AreEqual(30, later.DamageDone);
        }

        [TestMethod]
        public void BowDoubleDamage_LogSequenceCountsEachShotOnce()
        {
            var logParser = container.Resolve<LogParser>();
            var logEvents = container.Resolve<LogEvents>();
            var youDamage = 0;
            logEvents.DamageEvent += (s, e) =>
            {
                if (e.AttackerName == "You")
                {
                    youDamage += e.DamageDone;
                }
            };

            var d = new DateTime(2026, 11, 28, 10, 8, 49);
            logParser.Push("Booombooom begins to cast a spell.", d);
            d = d.AddSeconds(1);
            logParser.Push("Sievesharez says out of character, 'GL 333 Rune -- Treun'", d);
            logParser.Push("Your bow shot did double dmg.", d);
            logParser.Push("Sontalak was hit by non-melee for 4 points of damage.", d);
            logParser.Push("You hit Sontalak for 4 points of damage.", d);
            logParser.Push("Exfil begins to cast a spell.", d);
            d = d.AddSeconds(2);
            logParser.Push("Xsistanze Scores a critical hit!(42)", d);
            d = d.AddSeconds(1);
            logParser.Push("Asuka begins to move faster.", d);
            logParser.Push("Your bow shot did double dmg.", d);
            logParser.Push("Sontalak was hit by non-melee for 48 points of damage.", d);
            logParser.Push("You hit Sontalak for 48 points of damage.", d);
            logParser.Push("Lovesarrows begins to cast a spell.", d);

            Assert.AreEqual(52, youDamage);
        }

        [TestMethod]
        public void PetLifetap_NonMeleeIsCreditedToYourPet()
        {
            container.Resolve<PetViewModel>().PetName = "Vobeker";
            var d = new DateTime(2022, 11, 21, 16, 58, 16);
            Assert.IsNull(parser.Match("Vobeker beams a smile at an ancient shard wyvern", d, 0, false));
            _ = parser.Match("Vobeker says 'Ahhh, I feel much better now...'", d, 1, false);

            var proc = parser.Match("an ancient shard wyvern was hit by non-melee for 48 points of damage.", d, 2, false);
            Assert.IsNotNull(proc);
            Assert.AreEqual("Vobeker", proc.AttackerName);
            Assert.AreEqual("an ancient shard wyvern", proc.TargetName);
            Assert.AreEqual(48, proc.DamageDone);

            // the proc is used up: your next nuke is yours
            var nuke = parser.Match("an ancient shard wyvern was hit by non-melee for 200 points of damage.", d, 3, false);
            Assert.AreEqual("You", nuke.AttackerName);
        }

        [TestMethod]
        public void PetLifetap_YourOwnLifetapProcStaysYours()
        {
            container.Resolve<PetViewModel>().PetName = "Vobeker";
            var d = new DateTime(2026, 11, 28, 9, 7, 59);
            _ = parser.Match("Smash beams a smile at a temple guardian", d, 0, false);
            _ = parser.Match("Smash says 'Ahhh, I feel much better now...'", d, 1, false);

            var proc = parser.Match("a temple guardian was hit by non-melee for 80 points of damage.", d, 2, false);
            Assert.AreEqual("You", proc.AttackerName);
        }

        [TestMethod]
        public void PetLifetap_SomeoneElsesPetDoesNotTakeYourDamage()
        {
            container.Resolve<PetViewModel>().PetName = "Vobeker";
            var d = new DateTime(2025, 1, 1, 18, 46, 48);
            _ = parser.Match("Snomel beams a smile at Derakor the Vindicator", d, 0, false);
            _ = parser.Match("Snomel says 'Ahhh, I feel much better now...'", d, 1, false);

            var nuke = parser.Match("Derakor the Vindicator was hit by non-melee for 300 points of damage.", d, 2, false);
            Assert.AreEqual("You", nuke.AttackerName);
        }

        [TestMethod]
        public void PetLifetap_UnknownPetNameStaysYours()
        {
            var d = new DateTime(2022, 11, 21, 16, 58, 16);
            _ = parser.Match("Vobeker beams a smile at an ancient shard wyvern", d, 0, false);

            var proc = parser.Match("an ancient shard wyvern was hit by non-melee for 48 points of damage.", d, 1, false);
            Assert.AreEqual("You", proc.AttackerName);
        }

        [TestMethod]
        public void PetLifetap_DifferentTargetOrLateLineStaysYours()
        {
            container.Resolve<PetViewModel>().PetName = "Vobeker";
            var d = new DateTime(2022, 11, 21, 16, 58, 16);
            _ = parser.Match("Vobeker beams a smile at an ancient shard wyvern", d, 0, false);

            var otherTarget = parser.Match("a shard wurm was hit by non-melee for 48 points of damage.", d, 1, false);
            Assert.AreEqual("You", otherTarget.AttackerName);

            var tooLate = parser.Match("an ancient shard wyvern was hit by non-melee for 48 points of damage.", d, 10, false);
            Assert.AreEqual("You", tooLate.AttackerName);
        }

        [TestMethod]
        public void PetLifetap_LogSequenceCreditsPetAndKeepsPetRank()
        {
            var logParser = container.Resolve<LogParser>();
            var logEvents = container.Resolve<LogEvents>();
            var pet = container.Resolve<PetViewModel>();
            var damage = new System.Collections.Generic.Dictionary<string, int>();
            logEvents.DamageEvent += (s, e) =>
            {
                damage.TryGetValue(e.AttackerName, out var sum);
                damage[e.AttackerName] = sum + e.DamageDone;
            };

            pet.PetSpell = container.Resolve<Pets>().PetSpellDictionary["Emissary of Thule"];

            var d = new DateTime(2022, 11, 21, 16, 58, 15);
            logParser.Push("Vobeker tells you, 'Attacking an ancient shard wyvern Master.'", d);
            logParser.Push("Vobeker slices an ancient shard wyvern for 52 points of damage.", d);
            Assert.AreEqual(0, pet.RankIndex);

            // 61 would read as rank 5/5 if proc damage were mistaken for a melee hit
            d = d.AddSeconds(1);
            logParser.Push("Vobeker beams a smile at an ancient shard wyvern", d);
            logParser.Push("Vobeker says 'Ahhh, I feel much better now...'", d);
            logParser.Push("an ancient shard wyvern was hit by non-melee for 61 points of damage.", d);
            logParser.Push("An ancient shard wyvern staggers.", d);
            logParser.Push("an ancient shard wyvern was hit by non-melee for 15 points of damage.", d);

            Assert.AreEqual("Vobeker", pet.PetName);
            Assert.AreEqual(52 + 61, damage["Vobeker"]);
            Assert.AreEqual(15, damage["You"]);
            Assert.AreEqual(0, pet.RankIndex);
        }

        private System.Collections.Generic.Dictionary<string, int> PushAndSumDamage(DateTime d, params string[] lines)
        {
            var logParser = container.Resolve<LogParser>();
            var logEvents = container.Resolve<LogEvents>();
            var damage = new System.Collections.Generic.Dictionary<string, int>();
            logEvents.DamageEvent += (s, e) =>
            {
                if (e.DamageType == "non-melee")
                {
                    damage.TryGetValue(e.AttackerName, out var sum);
                    damage[e.AttackerName] = sum + e.DamageDone;
                }
            };
            foreach (var line in lines)
            {
                logParser.Push(line, d);
            }
            return damage;
        }

        [TestMethod]
        public void DamageShield_YourPetsShieldIsCreditedToThePet()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 12, 7, 18, 36, 6),
                "Jarobn tells you, 'Attacking Dopple Pop Master.'",
                "Dopple Pop was burned.",
                "Dopple Pop was hit by non-melee for 25 points of damage.",
                "Dopple Pop hits Jarobn for 74 points of damage.");

            Assert.AreEqual(25, damage["Jarobn"]);
            Assert.IsFalse(damage.ContainsKey("You"));
        }

        [TestMethod]
        public void DamageShield_YourShieldStaysYoursWhenYouHaveAPet()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 12, 18, 21, 41, 52),
                "Jarobn tells you, 'Attacking Velcra`Dron Master.'",
                "Velcra`Dron was burned.",
                "Velcra`Dron was hit by non-melee for 33 points of damage.",
                "Velcra`Dron hits YOU for 594 points of damage.",
                "A manticore was tormented.",
                "a manticore was hit by non-melee for 10 points of damage.",
                "A manticore tries to kick YOU, but misses!");

            Assert.AreEqual(43, damage["You"]);
            Assert.IsFalse(damage.ContainsKey("Jarobn"));
        }

        [TestMethod]
        public void DamageShield_PetTankingOutOfViewIsCreditedToThePet()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 12, 9, 7, 36, 22),
                "Jarobn tells you, 'Attacking Pela Master.'",
                "Pela was burned.",
                "Pela was hit by non-melee for 25 points of damage.",
                "Pela was burned.",
                "Pela was hit by non-melee for 25 points of damage.",
                "Taunting attacker, Master.");

            Assert.AreEqual(50, damage["Jarobn"]);
            Assert.IsFalse(damage.ContainsKey("You"));
        }

        [TestMethod]
        public void DamageShield_YourShieldKillingTheMobStaysYours()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 11, 26, 9, 29, 14),
                "Jarobn tells you, 'Attacking Cmdr Windstream Master.'",
                "Cmdr Windstream was tormented.",
                "Cmdr Windstream was hit by non-melee for 8 points of damage.",
                "You have slain Cmdr Windstream!");

            Assert.AreEqual(8, damage["You"]);
        }

        [TestMethod]
        public void DamageShield_NoPetMeansItIsYours()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 12, 9, 7, 36, 22),
                "Pela was burned.",
                "Pela was hit by non-melee for 25 points of damage.",
                "Taunting attacker, Master.");

            Assert.AreEqual(25, damage["You"]);
        }

        [TestMethod]
        public void DamageShield_NukeWithoutShieldEmoteIsNotHeld()
        {
            var damage = PushAndSumDamage(new DateTime(2026, 12, 7, 18, 4, 56),
                "Jarobn tells you, 'Attacking Treasure Chest Master.'",
                "Treasure Chest was hit by non-melee for 810 points of damage.");

            Assert.AreEqual(810, damage["You"]);
        }

        [TestMethod]
        public void TestLevelDetectionThroughKick()
        {
            var message = "You backstab a snow dervish for 56 points of damage.";
            _ = parser.Match(message, DateTime.Now, 0, false);
            var player = container.Resolve<ActivePlayer>();
            player.Player = new PlayerInfo { };

            Assert.IsNull(player.Player.PlayerClass);
        }
    }
}

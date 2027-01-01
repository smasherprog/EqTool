using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    // When to call IN and OUT: the calls a fight's stuns and roars lead to, ticked along like the
    // app does it.
    [TestClass]
    public class InOutCallsTests
    {
        private static readonly DateTime Start = new DateTime(2027, 1, 1, 9, 28, 0);

        // Plays the casts that were seen (in seconds) and lists each change of call with the second it came at.
        private static List<string> Play(double[] stuns, double[] roars, double until)
        {
            var calls = new InOutCalls(
                new InOutCast { Name = "stun", Recast = TimeSpan.FromSeconds(12) },
                new InOutCast { Name = "roar", Recast = TimeSpan.FromSeconds(36) });
            var changes = new List<string>();
            var last = InOutCall.None;
            for (var tick = 0; tick <= until * 5; tick++)
            {
                var second = tick / 5.0;
                var now = Start.AddSeconds(second);
                if (stuns.Contains(second))
                {
                    calls.BreathSeen(now);
                }
                if (roars.Contains(second))
                {
                    calls.RoarSeen(now);
                }
                calls.Update(now);
                if (calls.Call != last)
                {
                    last = calls.Call;
                    changes.Add($"{last} {second}");
                }
            }
            return changes;
        }

        [TestMethod]
        public void CallsInAfterEachStunThatLeavesTimeBeforeTheRoar()
        {
            CollectionAssert.AreEqual(
                new[] { "StayOut 1", "In 8", "Out 15", "In 20", "Out 27", "StayOut 33" },
                Play(stuns: new double[] { 8, 20, 32 }, roars: new double[] { 0 }, until: 35));
        }

        [TestMethod]
        public void CallsInThreeTimesWhenTheStunLandsWithTheRoar()
        {
            CollectionAssert.AreEqual(
                new[] { "In 0", "Out 7", "In 12", "Out 19", "In 24", "Out 31" },
                Play(stuns: new double[] { 0, 12, 24 }, roars: new double[] { 0 }, until: 35));
        }

        [TestMethod]
        public void WaitsAMomentForARoarThatLandsJustAfterTheStun()
        {
            CollectionAssert.AreEqual(
                new[] { "In 0.8", "Out 7" },
                Play(stuns: new double[] { 0 }, roars: new double[] { 0.8 }, until: 10));
        }

        [TestMethod]
        public void StaysOutUntilARoarIsSeen()
        {
            CollectionAssert.AreEqual(
                new[] { "StayOut 1", "In 39", "Out 46" },
                Play(stuns: new double[] { 0, 13, 26, 39 }, roars: new double[] { 30 }, until: 48));
        }

        [TestMethod]
        public void StaysOutAfterAMissedRoarUntilOneIsSeen()
        {
            // the roar due at 36 goes unseen; the one at 73 is seen
            CollectionAssert.AreEqual(
                new[] { "In 0", "Out 7", "In 13", "Out 20", "StayOut 27", "In 78", "Out 85" },
                Play(stuns: new double[] { 0, 13, 26, 39, 52, 65, 78 }, roars: new double[] { 0, 73 }, until: 88));
        }

        [TestMethod]
        public void StaysOutAfterAMissedStunUntilOneIsSeen()
        {
            // the stun due at 13 goes unseen; the one at 20 is seen
            CollectionAssert.AreEqual(
                new[] { "In 0", "Out 7", "StayOut 16.2", "In 20", "Out 27" },
                Play(stuns: new double[] { 0, 20 }, roars: new double[] { 0 }, until: 30));
        }

        [TestMethod]
        public void StopsWhenNothingIsSeenAnymore()
        {
            CollectionAssert.AreEqual(
                new[] { "In 0", "Out 7", "StayOut 16.2", "None 40" },
                Play(stuns: new double[] { 0 }, roars: new double[] { 0 }, until: 120));
        }

        [TestMethod]
        public void StaysOutTheWholeFightWhenOnlyStunsAreSeen()
        {
            CollectionAssert.AreEqual(
                new[] { "StayOut 1", "None 110" },
                Play(stuns: new double[] { 0, 13, 26, 39, 52, 65, 78 }, roars: new double[0], until: 150));
        }

        [TestMethod]
        public void StaysOutTheWholeFightWhenOnlyRoarsAreSeen()
        {
            CollectionAssert.AreEqual(
                new[] { "StayOut 1", "None 151" },
                Play(stuns: new double[0], roars: new double[] { 0, 37, 73, 111 }, until: 170));
        }

        // A fight logged on 2027-01-01, in seconds after 9:28:00: nobody following the calls would
        // have been in when a stun or roar landed.
        [TestMethod]
        public void NothingLandsOnAnyoneFollowingTheCallsInARealFight()
        {
            var stuns = new double[] { 4, 17, 30, 45, 59, 72, 87 };
            var roars = new double[] { 5, 42, 78 };

            var changes = Play(stuns, roars, until: 95);

            CollectionAssert.AreEqual(
                new[] { "In 5", "Out 11", "In 17", "Out 24", "In 30", "Out 36", "In 45", "Out 52", "In 59", "Out 66", "StayOut 73", "In 87", "Out 94" },
                changes);
        }
    }

    // The banner and the spoken calls, run through the log parser.
    [TestClass]
    public class ZlandicarInOutTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly InOutCallsHandler handler;
        private readonly List<string> banner = new List<string>();
        private readonly List<string> spoken = new List<string>();

        public ZlandicarInOutTests()
        {
            player.Player.Zone = "necropolis";
            // the built-in Resist trigger speaks too
            container.Resolve<EQToolSettings>().Triggers.Clear();
            logParser = container.Resolve<LogParser>();
            handler = container.Resolve<IEnumerable<BaseHandler>>().OfType<InOutCallsHandler>().Single();
            container.Resolve<LogEvents>().InOutBannerEvent += (s, e) => banner.Add(e.Text);
            ((TextToSpeachFake)container.Resolve<ITextToSpeach>()).TextToSpeachCallback = spoken.Add;
        }

        private void Push(params string[] lines)
        {
            foreach (var line in lines)
            {
                logParser.Push(line, DateTime.Now);
            }
        }

        private void Tick(double seconds)
        {
            handler.Tick(DateTime.UtcNow.AddSeconds(seconds));
        }

        [TestMethod]
        [DataRow("You flee in terror.", "Your eardrums rupture.  You have taken 900 points of damage.")]
        [DataRow("You flee in terror.", "Deadrage staggers with intense pain.")]
        [DataRow("You resist the Dragon Roar spell!", "You resist the Stun Breath spell!")]
        public void CallsInThenOutWhoeverWasHit(string roar, string stun)
        {
            Push(roar, stun, stun);
            Tick(0.2);
            Tick(3.5);
            Tick(7.5);

            CollectionAssert.AreEqual(new[] { "IN 7", "IN 4", "OUT" }, banner);
            CollectionAssert.AreEqual(new[] { "In", "Out" }, spoken);
        }

        [TestMethod]
        public void SaysToStayOutWhenNoRoarWasSeen()
        {
            Push("You resist the Stun Breath spell!");
            Tick(0.2);
            Assert.IsTrue(handler.IsTicking, "Still waiting to see whether a roar landed along with the stun.");
            Tick(1.5);

            CollectionAssert.AreEqual(new[] { "STAY OUT" }, banner);
            CollectionAssert.AreEqual(new[] { "Stay out" }, spoken);
        }

        [TestMethod]
        public void SaysToStayOutWhenNoStunWasSeen()
        {
            Push("You flee in terror.");
            Tick(0.2);
            Assert.IsTrue(handler.IsTicking, "Still waiting to see whether a stun landed along with the roar.");
            Tick(1.5);

            CollectionAssert.AreEqual(new[] { "STAY OUT" }, banner);
            CollectionAssert.AreEqual(new[] { "Stay out" }, spoken);
        }

        [TestMethod]
        [DataRow("Zlandicar has been slain by Deadrage!")]
        [DataRow("You have entered Western Wastes.")]
        public void TakesTheBannerDownWhenTheFightIsOver(string line)
        {
            Push("You flee in terror.", "You resist the Stun Breath spell!");
            Tick(0.2);
            Push(line);

            CollectionAssert.AreEqual(new[] { "IN 7", null }, banner);
            Assert.IsFalse(handler.IsTicking);
        }

        [TestMethod]
        [DataRow("templeveeshan", "You resist the Stun Breath spell!")]
        [DataRow("necropolis", "Bob says, 'Deadrage staggers with intense pain.'")]
        [DataRow("necropolis", "Zlandicar begins to cast a spell.")]
        public void IgnoresOtherZonesAndLines(string zone, string line)
        {
            player.Player.Zone = zone;
            Push(line);
            Tick(1.5);

            Assert.AreEqual(0, banner.Count + spoken.Count);
        }

        [TestMethod]
        [DataRow("necropolis", "Stun Breath", true, "In")]
        [DataRow("necropolis", "Stun Breath", false, "Resisted")]
        [DataRow("necropolis", "Putrefy Flesh", true, "Resisted")]
        [DataRow("westwastes", "Dragon Roar", true, "Resisted")]
        public void TheCallIsSaidInsteadOfResisted(string zone, string spell, bool callsAudio, string expected)
        {
            container.Resolve<EQToolSettings>().Triggers.Add(BuiltInTriggers.CreateResist());
            var shown = new List<string>();
            container.Resolve<LogEvents>().OverlayEvent += (s, e) => shown.Add(e.Text);
            player.Player.Zone = zone;
            player.Player.InOutCallsAudio = callsAudio;
            Push("You flee in terror.", $"You resist the {spell} spell!");
            Tick(0.2);

            CollectionAssert.AreEqual(new[] { expected }, spoken);
            CollectionAssert.AreEqual(new[] { $"Resisted: {spell}" }, shown);
        }

        // a /who names the zone just as zoning in does
        [TestMethod]
        public void AWhoDuringTheFightChangesNothing()
        {
            Push("You flee in terror.", "You resist the Stun Breath spell!");
            Tick(0.2);
            Push("There are 42 players in Dragon Necropolis.");
            Tick(7.5);

            CollectionAssert.AreEqual(new[] { "IN 7", "OUT" }, banner);
            CollectionAssert.AreEqual(new[] { "In", "Out" }, spoken);
        }

        [TestMethod]
        public void ARoarFromTheTestButtonDoesNotCountInARealFight()
        {
            logParser.Push("You resist the Dragon Roar spell!", DateTime.Now, isTest: true);
            Push("You resist the Stun Breath spell!");
            Tick(1.5);

            CollectionAssert.AreEqual(new[] { "STAY OUT" }, banner);
        }

        [TestMethod]
        public void TheTestButtonIsIgnoredDuringARealFight()
        {
            Push("You resist the Stun Breath spell!");
            Tick(1.5);
            logParser.Push("You resist the Dragon Roar spell!", DateTime.Now, isTest: true);
            logParser.Push("You resist the Stun Breath spell!", DateTime.Now, isTest: true);
            Tick(1.7);

            CollectionAssert.AreEqual(new[] { "STAY OUT" }, banner);
        }

        [TestMethod]
        public void TheTestButtonWorksInAnyZone()
        {
            player.Player.Zone = "freportw";
            logParser.Push("You resist the Dragon Roar spell!", DateTime.Now, isTest: true);
            logParser.Push("You resist the Stun Breath spell!", DateTime.Now, isTest: true);
            Tick(0.2);

            CollectionAssert.AreEqual(new[] { "IN 7" }, banner);
        }

        [TestMethod]
        public void TextAndAudioCanBeSwitchedOff()
        {
            player.Player.InOutCallsOverlay = false;
            player.Player.InOutCallsAudio = false;
            Push("You flee in terror.", "You resist the Stun Breath spell!");
            Tick(0.2);

            Assert.AreEqual(0, banner.Count + spoken.Count);
        }
    }
}

using Autofac;
using EQTool;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQToolShared;
using EQToolShared.Enums;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;

namespace EQtoolsTests
{
    // Lines from the settings window's Test buttons (pushed with isTest) work on this computer like
    // lines from the game, but must not reach the server or other players.
    [TestClass]
    public class TestLineTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly LogEvents logEvents;
        private readonly TombstoneHandler tombstoneHandler;
        private readonly List<TombstoneShareEvent> shared = new List<TombstoneShareEvent>();
        private readonly HttpRecorder server = new HttpRecorder();
        private readonly HttpClient realClient = App.httpclient;
        private const string Zone = "templeveeshan";
        private const string Death = "You have been slain by a brigand!";

        public TestLineTests()
        {
            App.httpclient = new HttpClient(server);
            player.Player.Server = Servers.Green;
            logParser = container.Resolve<LogParser>();
            logEvents = container.Resolve<LogEvents>();
            _ = container.Resolve<ZoneActivityTrackingService>();
            tombstoneHandler = Handler<TombstoneHandler>();
            logEvents.TombstoneShareEvent += (s, e) => shared.Add(e);
        }

        [TestCleanup]
        public void Cleanup()
        {
            App.httpclient = realClient;
        }

        private void PushTest(string line)
        {
            logParser.Push(line, DateTime.Now, isTest: true);
        }

        // The test container registers handlers only as BaseHandler; take the instance the log parser uses.
        private T Handler<T>() where T : BaseHandler
        {
            return container.Resolve<IEnumerable<BaseHandler>>().OfType<T>().Single();
        }

        [TestMethod]
        public void TestDeathsLoopButLeaveNoTombstone()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            for (var i = 0; i < 4; i++)
            {
                PushTest(Death);
            }

            Assert.IsTrue(Handler<DeathLoopHandler>().IsDeathLooping());
            Assert.IsEmpty(shared);
            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
        }

        [TestMethod]
        public void TestLinesDoNotMoveTheNextRealTombstone()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            PushTest("Your Location is 1.00, 2.00, 3.00");
            PushTest(Death);
            PushTest("You have entered Temple of Veeshan.");
            logParser.Push(Death, DateTime.Now);

            Assert.AreEqual(100.5, shared.Single().Tombstone.X.Value, 0.01);
        }

        [TestMethod]
        public void TestResurrectionLeavesTheRealTombstone()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            logParser.Push(Death, DateTime.Now);
            PushTest("You regain some experience from resurrection.");

            Assert.HasCount(1, tombstoneHandler.GetTombstones(Zone));
            Assert.IsFalse(shared.Single().Removed);
        }

        [TestMethod]
        public void TestLinesAreNotSentToTheServer()
        {
            var lines = new[]
            {
                "The gods have awoken to unleash their wrath across Norrath.",
                Zones.Boats.First(a => !string.IsNullOrWhiteSpace(a.StartAnnoucement)).StartAnnoucement,
                "You have slain Scout Charisa!",
                "Scout Charisa scowls at you, ready to attack -- what would you like your tombstone to say?",
                $"You slash {Zones.KaelFactionMobs.First()} for 10 points of damage."
            };

            foreach (var line in lines)
            {
                PushTest(line);
            }
            // Sending happens in the background, so give anything sent by mistake time to show up.
            Thread.Sleep(300);
            Assert.IsEmpty(Sent());

            foreach (var line in lines)
            {
                logParser.Push(line, DateTime.Now);
            }
            Assert.IsTrue(SpinWait.SpinUntil(() => Sent().Count == lines.Length, TimeSpan.FromSeconds(10)), string.Join(Environment.NewLine, Sent()));
        }

        private List<string> Sent()
        {
            return server.RequestsTo("/api/zone/").Concat(server.RequestsTo("/api/boat/seen")).ToList();
        }

        [TestMethod]
        public void TestLineStillFiresTriggers()
        {
            var settings = container.Resolve<EQToolSettings>();
            var trigger = new Trigger { TriggerId = Guid.NewGuid(), TriggerName = "Mine", TriggerEnabled = true, UseRegex = false, SearchText = "hello there", Category = "Default" };
            settings.Triggers.Insert(0, trigger);
            Trigger fired = null;
            Handler<TriggerHandler>().TriggerFired += (s, e) => fired = e;

            PushTest("hello there");

            Assert.AreSame(trigger, fired);
        }

        [TestMethod]
        public void EventRaisedLaterByATestLineIsMarked()
        {
            var camps = new System.Collections.Concurrent.ConcurrentQueue<bool>();
            logEvents.CampEvent += (s, e) => camps.Enqueue(e.IsTest);

            // the camp parser waits six seconds before it raises the event
            PushTest("It will take about 5 more seconds to prepare your camp.");

            Assert.IsTrue(SpinWait.SpinUntil(() => !camps.IsEmpty, TimeSpan.FromSeconds(20)));
            Assert.IsTrue(camps.Single());
        }
    }
}

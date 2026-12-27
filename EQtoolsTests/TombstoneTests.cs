using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQTool.Services.Parsing;
using EQToolShared.Enums;
using EQToolShared.HubModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class TombstoneTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly LogEvents logEvents;
        private readonly TombstoneHandler tombstoneHandler;
        private readonly List<TombstoneShareEvent> shared = new List<TombstoneShareEvent>();
        private const string Zone = "templeveeshan";

        public TombstoneTests()
        {
            logParser = container.Resolve<LogParser>();
            logEvents = container.Resolve<LogEvents>();
            // The test container registers handlers only as BaseHandler; take the instance the log parser uses.
            tombstoneHandler = container.Resolve<IEnumerable<BaseHandler>>().OfType<TombstoneHandler>().Single();
            logEvents.TombstoneShareEvent += (s, e) => shared.Add(e);
            player.Player.Server = Servers.Green;
            player.Player.GuildName = "Pigs";
        }

        private static SignalrTombstone RemoteTombstone(DateTime timeOfDeathUtc)
        {
            return new SignalrTombstone
            {
                Id = Guid.NewGuid(),
                Name = "Otherguy",
                Server = Servers.Green,
                Zone = Zone,
                X = 1,
                Y = 2,
                Z = 3,
                TimeOfDeathUtc = timeOfDeathUtc
            };
        }

        [TestMethod]
        public void ResurrectionParserMatches()
        {
            var parser = container.Resolve<ResurrectionParser>();
            Assert.IsNotNull(parser.Match("You regain some experience from resurrection.", DateTime.Now, 0, false));
            Assert.IsNull(parser.Match("You gain experience!!", DateTime.Now, 0, false));
        }

        [TestMethod]
        public void DeathAfterLocAddsAndSharesTombstone()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            logParser.Push("You have been slain by a brigand!", DateTime.Now);

            var tombstone = tombstoneHandler.GetTombstones(Zone).Single();
            Assert.AreEqual("pigy", tombstone.Name);
            Assert.AreEqual("a brigand", tombstone.Killer);
            Assert.AreEqual(100.5, tombstone.X.Value, 0.01);
            Assert.AreEqual(-200.25, tombstone.Y.Value, 0.01);
            Assert.AreEqual(3.1, tombstone.Z.Value, 0.01);
            Assert.AreEqual(Servers.Green, tombstone.Server);
            Assert.AreEqual("Pigs", tombstone.GuildName);

            var share = shared.Single();
            Assert.IsFalse(share.Removed);
            Assert.AreEqual(tombstone.Id, share.Tombstone.Id);
        }

        [TestMethod]
        public void DeathWithoutLocAddsNothing()
        {
            logParser.Push("You have been slain by a brigand!", DateTime.Now);

            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
            Assert.IsEmpty(shared);
        }

        [TestMethod]
        public void LocFromBeforeZoningIsNotUsed()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            logParser.Push("You have entered Temple of Veeshan.", DateTime.Now);
            logParser.Push("You have been slain by a brigand!", DateTime.Now);

            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
        }

        [TestMethod]
        public void OneDeathMakesOneTombstone()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            logParser.Push("You have been slain by a brigand!", DateTime.Now);
            logParser.Push("You died.", DateTime.Now);

            Assert.HasCount(1, tombstoneHandler.GetTombstones(Zone));
        }

        [TestMethod]
        public void SomeoneElseDyingAddsNothing()
        {
            logParser.Push("Your Location is 100.50, -200.25, 3.10", DateTime.Now);
            logParser.Push("Otherguy has been slain by a brigand!", DateTime.Now);

            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
        }

        [TestMethod]
        public void ResurrectionClearsNewestOwnTombstoneForEveryone()
        {
            logParser.Push("Your Location is 1, 1, 1", DateTime.Now.AddMinutes(-10));
            logParser.Push("You have been slain by a brigand!", DateTime.Now.AddMinutes(-10));
            logParser.Push("Your Location is 2, 2, 2", DateTime.Now);
            logParser.Push("You have been slain by a brigand!", DateTime.Now);
            var newest = tombstoneHandler.GetTombstones(Zone).OrderByDescending(a => a.TimeOfDeathUtc).First();
            shared.Clear();

            logParser.Push("You regain some experience from resurrection.", DateTime.Now);

            var left = tombstoneHandler.GetTombstones(Zone).Single();
            Assert.AreNotEqual(newest.Id, left.Id);
            var share = shared.Single();
            Assert.IsTrue(share.Removed);
            Assert.AreEqual(newest.Id, share.Tombstone.Id);
        }

        [TestMethod]
        public void ResurrectionWithoutLocalTombstoneStillAsksServerToClear()
        {
            logParser.Push("You regain some experience from resurrection.", DateTime.Now);

            var share = shared.Single();
            Assert.IsTrue(share.Removed);
            Assert.AreEqual(Guid.Empty, share.Tombstone.Id);
            Assert.AreEqual("pigy", share.Tombstone.Name);
            Assert.AreEqual(Servers.Green, share.Tombstone.Server);
        }

        [TestMethod]
        public void RemoteTombstoneIsAddedAndRemoved()
        {
            var remote = RemoteTombstone(DateTime.UtcNow);
            SignalrTombstone added = null, removed = null;
            tombstoneHandler.TombstoneAdded += (s, e) => added = e;
            tombstoneHandler.TombstoneRemoved += (s, e) => removed = e;

            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = remote });
            Assert.AreEqual(remote.Id, added?.Id);
            Assert.HasCount(1, tombstoneHandler.GetTombstones(Zone));

            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = remote, Removed = true });
            Assert.AreEqual(remote.Id, removed?.Id);
            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
            Assert.IsEmpty(shared);
        }

        [TestMethod]
        public void DeletedTombstoneIsNotAddedAgain()
        {
            var remote = RemoteTombstone(DateTime.UtcNow);
            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = remote });

            tombstoneHandler.Delete(remote.Id);
            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = remote });

            Assert.IsEmpty(tombstoneHandler.GetTombstones(Zone));
        }

        [TestMethod]
        public void TombstonesExpireAfterTwoHours()
        {
            var old = RemoteTombstone(DateTime.UtcNow.AddHours(-2).AddMinutes(-1));
            var recent = RemoteTombstone(DateTime.UtcNow.AddHours(-2).AddMinutes(1));

            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = old });
            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = recent });

            Assert.AreEqual(recent.Id, tombstoneHandler.GetTombstones(Zone).Single().Id);
            Assert.IsTrue(recent.IsExpired(DateTime.UtcNow.AddMinutes(2)));
        }
    }
}

using Autofac;
using EQTool;
using EQTool.Services;
using EQToolShared.APIModels.PlayerControllerModels;
using EQToolShared.Enums;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;

namespace EQtoolsTests
{
    [TestClass]
    public class PlayerTrackerServiceTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly PlayerTrackerService tracker;
        private readonly HttpRecorder server = new HttpRecorder();
        private readonly HttpClient realClient = App.httpclient;

        public PlayerTrackerServiceTests()
        {
            App.httpclient = new HttpClient(server);
            player.Player.Server = Servers.Green;
            logParser = container.Resolve<LogParser>();
            tracker = container.Resolve<PlayerTrackerService>();
            tracker.UploadRetryDelay = TimeSpan.FromMilliseconds(1);
        }

        [TestCleanup]
        public void Cleanup()
        {
            App.httpclient = realClient;
        }

        private void Who(string playerLine, bool isTest = false)
        {
            foreach (var line in new[] { "Players on EverQuest:", "---------------------------", playerLine })
            {
                // a player's line starts with a bracket too, so the timestamp has to be there already
                logParser.Push($"[Mon Feb 04 20:14:46 2025] {line}", isTest);
            }
        }

        // What the 20 second timer does, waiting for the upload it starts.
        private void Sync()
        {
            tracker.UITimer_Elapsed(null, null);
            Assert.IsTrue(tracker.uploads.Wait(TimeSpan.FromSeconds(30)));
        }

        private List<Player> Uploaded => server.RequestsTo("/api/player/upsertplayers")
            .SelectMany(a => JsonConvert.DeserializeObject<PlayerUpdateRequest>(a.Substring(a.IndexOf('{'))).Players)
            .ToList();

        [TestMethod]
        public void NewerWhoReplacesLevelAndGuild()
        {
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Who("[51 Druid] Foobar (Halfling) <New Guild>");

            var known = tracker.GetPlayer("Foobar");
            Assert.AreEqual(51, known.Level);
            Assert.AreEqual("New Guild", known.GuildName);
            Assert.AreEqual(PlayerClasses.Druid, known.PlayerClass);
        }

        [TestMethod]
        public void AnonymousWhoKeepsWhatIsKnown()
        {
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Who("[ANONYMOUS] Foobar");

            var known = tracker.GetPlayer("Foobar");
            Assert.AreEqual(50, known.Level);
            Assert.AreEqual("Old Guild", known.GuildName);
            Assert.AreEqual(PlayerClasses.Druid, known.PlayerClass);
        }

        [TestMethod]
        public void ChangeIsUploadedOnce()
        {
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Sync();
            Who("[51 Druid] Foobar (Halfling) <New Guild>");
            Sync();
            Who("[51 Druid] Foobar (Halfling) <New Guild>");
            Sync();

            Assert.HasCount(2, Uploaded);
            Assert.AreEqual(51, Uploaded.Last().Level);
            Assert.AreEqual("New Guild", Uploaded.Last().GuildName);
        }

        [TestMethod]
        public void SecondChangeBeforeTheUploadIsNotLost()
        {
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Sync();
            Who("[51 Druid] Foobar (Halfling) <Old Guild>");
            Who("[52 Druid] Foobar (Halfling) <New Guild>");
            Sync();

            Assert.HasCount(2, Uploaded);
            Assert.AreEqual(52, Uploaded.Last().Level);
            Assert.AreEqual("New Guild", Uploaded.Last().GuildName);
        }

        [TestMethod]
        public void UploadIsSentAgainUntilTheServerIsBack()
        {
            var failures = 0;
            var ok = server.Reply;
            server.Reply = () =>
            {
                failures++;
                if (failures == 1)
                {
                    throw new HttpRequestException("no connection");
                }
                return failures == 2 ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : ok();
            };

            // no player without a class here, as looking those up would use a reply too
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Sync();
            Assert.HasCount(3, Uploaded);

            Sync();
            Assert.HasCount(3, Uploaded);
        }

        [TestMethod]
        public void UploadIsGivenUpAfterTooManyFailures()
        {
            server.Reply = () => new HttpResponseMessage(HttpStatusCode.InternalServerError);
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Sync();
            Assert.HasCount(PlayerTrackerService.MaxUploadAttempts, Uploaded);
        }

        [TestMethod]
        public void RefusedUploadIsNotSentAgain()
        {
            server.Reply = () => new HttpResponseMessage(HttpStatusCode.BadRequest);
            Who("[50 Druid] Foobar (Halfling) <Old Guild>");
            Sync();
            Assert.HasCount(1, Uploaded);
        }

        [TestMethod]
        public void WhoFromATestButtonIsIgnored()
        {
            Who("[50 Druid] Foobar (Halfling) <Old Guild>", isTest: true);
            Sync();

            Assert.IsNull(tracker.GetPlayer("Foobar"));
            Assert.IsEmpty(Uploaded);
        }
    }
}

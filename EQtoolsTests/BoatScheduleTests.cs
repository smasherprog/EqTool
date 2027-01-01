using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQTool.Services.Parsing;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared;
using EQToolShared.APIModels.BoatControllerModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace EQtoolsTests
{

    [TestClass]
    public class BoatScheduleTests : BaseTestClass
    {
        private readonly BoatScheduleService boatScheduleService;
        private readonly List<BoatViewModel> boatViewModelList = new List<BoatViewModel>();

        public BoatScheduleTests()
        {
            boatScheduleService = container.Resolve<BoatScheduleService>();
            foreach (var item in Zones.Boats)
            {
                boatViewModelList.Add(new BoatViewModel
                {
                    Name = item.PrettyName,
                    Boat = item,
                    TotalDuration = TimeSpan.FromSeconds(item.TripTimeInSeconds)
                });
            }
        }

        [TestMethod]
        public void BoatAnnouncementsRaiseBoatEvent()
        {
            var logParser = container.Resolve<LogParser>();
            var logEvents = container.Resolve<LogEvents>();
            BoatEvent boatEvent = null;
            logEvents.BoatEvent += (s, e) => boatEvent = e;
            foreach (var item in Zones.Boats.Where(a => !string.IsNullOrWhiteSpace(a.StartAnnoucement)))
            {
                boatEvent = null;
                logParser.Push(item.StartAnnoucement, DateTime.Now);
                Assert.IsNotNull(boatEvent, item.StartAnnoucement);
                Assert.AreEqual(item.Boat, boatEvent.Boat);
                Assert.AreEqual(item.StartPoint, boatEvent.StartPoint);
            }
        }

        [TestMethod]
        public void HidingBoatsAppliesToEveryCharacter()
        {
            var settings = container.Resolve<EQToolSettings>();
            var spellWindow = container.Resolve<SpellWindowViewModel>();
            var boats = spellWindow.SpellList.OfType<BoatViewModel>().ToList();
            Assert.IsNotEmpty(boats);

            spellWindow.UpdateSpells(100);
            Assert.IsTrue(boats.All(a => a.ColumnVisibility == Visibility.Visible));

            settings.ShowBoatSchedule = false;
            spellWindow.UpdateSpells(100);
            Assert.IsTrue(boats.All(a => a.ColumnVisibility == Visibility.Collapsed));

            player.Player = new PlayerInfo { Name = "otherpig", Zone = "gfaydark" };
            spellWindow.UpdateSpells(100);
            Assert.IsTrue(boats.All(a => a.ColumnVisibility == Visibility.Collapsed));
        }

        [TestMethod]
        public void SettingsSavedWithBoatSchedulePerCharacterStillLoad()
        {
            var settings = JsonConvert.DeserializeObject<EQToolSettings>(@"{ ""Players"": [ { ""Name"": ""pigy"", ""BoatSchedule"": true } ] }");

            Assert.AreEqual("pigy", settings.Players.Single().Name);
            Assert.IsTrue(settings.ShowBoatSchedule);
        }

        [TestMethod]
        public void HappyTimeNotPassedOasis()
        {
            var d = DateTimeOffset.Now;
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.BarrelBarge,
                LastSeen = d.AddSeconds(-10),
                StartPoint = "oasis"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var endZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == startZoneBoat.EndPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            var endBoat = boatViewModelList.FirstOrDefault(a => a.Boat.Boat == boat.Boat && startBoat.Boat.EndPoint == a.Boat.StartPoint);
            Assert.AreEqual(109, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
            Assert.AreEqual(500, (int)endBoat.TotalRemainingDuration.TotalSeconds, 1);
        }

        [TestMethod]
        public void HappyTimePassedOasis()
        {
            var d = DateTimeOffset.Now;
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.BarrelBarge,
                LastSeen = d.AddSeconds(-200),
                StartPoint = "oasis"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var endZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == startZoneBoat.EndPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            var endBoat = boatViewModelList.FirstOrDefault(a => a.Boat.Boat == boat.Boat && startBoat.Boat.EndPoint == a.Boat.StartPoint);
            Assert.AreEqual(698, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
            Assert.AreEqual(310, (int)endBoat.TotalRemainingDuration.TotalSeconds, 1);
        }

        [TestMethod]
        public void HappyTimePassedOasisManyTimes()
        {
            var d = DateTimeOffset.Now;
            var oasisboat = Zones.Boats.FirstOrDefault(a => a.Boat == Boats.BarrelBarge);
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.BarrelBarge,
                LastSeen = d.AddSeconds((oasisboat.TripTimeInSeconds * -5) - 10),
                StartPoint = "oasis"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var endZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == startZoneBoat.EndPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            var endBoat = boatViewModelList.FirstOrDefault(a => a.Boat.Boat == boat.Boat && startBoat.Boat.EndPoint == a.Boat.StartPoint);
            Assert.AreEqual(109, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
            Assert.AreEqual(500, (int)endBoat.TotalRemainingDuration.TotalSeconds, 1);
        }

        [TestMethod]
        public void HappyTimeNro()
        {
            var d = DateTimeOffset.Now;
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.NroIcecladBoat,
                LastSeen = d.AddSeconds(-10),
                StartPoint = "nro"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var endZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == startZoneBoat.EndPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            var endBoat = boatViewModelList.FirstOrDefault(a => a.Boat.Boat == boat.Boat && startBoat.Boat.EndPoint == a.Boat.StartPoint);
            Assert.AreEqual(508, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
            Assert.AreEqual(297, (int)endBoat.TotalRemainingDuration.TotalSeconds, 1);
        }

        //[TestMethod]
        //public void HappyTimeNroDrift()
        //{
        //    var d = DateTimeOffset.Now;
        //    var boat = new BoatActivityResponce
        //    {
        //        Boat = EQToolShared.Boats.NroIcecladBoat,
        //        LastSeen = DateTimeOffset.Parse("2025-02-21T04:45:19.5859369+00:00"),
        //        StartPoint = "nro"
        //    };
        //    this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Parse("2025-02-21T14:06:10.5866460+00:00"));
        //    var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
        //     var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
        //     Assert.AreEqual((int)startBoat.TotalRemainingDuration.TotalSeconds, 141, 1); 
        //}

        //[TestMethod]
        //public void HappyTimeNroDrift1()
        //{
        //    var d = DateTimeOffset.Now;
        //    var boat = new BoatActivityResponce
        //    {
        //        Boat = EQToolShared.Boats.NroIcecladBoat,
        //        LastSeen = DateTimeOffset.Parse("2025-02-20T23:16:39.0589055+00:00"),
        //        StartPoint = "nro"
        //    };
        //    this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Parse("2025-02-21T14:06:10.5866460+00:00"));
        //    var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
        //    var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
        //    Assert.AreEqual((int)startBoat.TotalRemainingDuration.TotalSeconds, 141, 1);
        //}

        [TestMethod]
        public void HappyTimeOverthere()
        {
            var d = DateTimeOffset.Now;
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.BloatedBelly,
                LastSeen = d.AddSeconds(-10),
                StartPoint = "overthere"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            Assert.AreEqual(1965, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
        }

        [TestMethod]
        public void HappyTimeOverthereOverTime()
        {
            var d = DateTimeOffset.Now;
            var overtherBoat = Zones.Boats.FirstOrDefault(a => a.Boat == Boats.BloatedBelly);
            var boat = new BoatActivityResponce
            {
                Boat = EQToolShared.Boats.BloatedBelly,
                LastSeen = d.AddSeconds(-overtherBoat.TripTimeInSeconds - 10),
                StartPoint = "overthere"
            };
            this.boatScheduleService.UpdateBoatInformation(boat, boatViewModelList, DateTimeOffset.Now);
            var startZoneBoat = Zones.Boats.FirstOrDefault(a => a.Boat == boat.Boat && a.StartPoint == boat.StartPoint);
            var startBoat = boatViewModelList.FirstOrDefault(a => a.Boat == startZoneBoat);
            Assert.AreEqual(1965, (int)startBoat.TotalRemainingDuration.TotalSeconds, 1);
        }
    }
}

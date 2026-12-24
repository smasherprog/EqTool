using Autofac;
using EQTool.Models;
using EQTool.Services.Parsing;
using EQTool.ViewModels;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EQtoolsTests
{
    [TestClass]
    public class FTETests : BaseTestClass
    {
        public FTETests()
        {
        }

        [TestMethod]
        public void Parse1()
        {
            var service = container.Resolve<FTEParser>();
            var player = container.Resolve<ActivePlayer>();
            player.Player = new PlayerInfo
            {
                Level = 54,
                PlayerClass = PlayerClasses.Cleric,
                Zone = "templeveeshan"
            };

            var d = service.Parse("Cekenar engages Tzvia!", DateTime.Now, 0);
            Assert.AreEqual("Tzvia", d.FTEPerson);
            Assert.AreEqual("Cekenar", d.NPCName);
        }

        [TestMethod]
        public void Prase2()
        {
            var service = container.Resolve<FTEParser>();
            var player = container.Resolve<ActivePlayer>();
            player.Player = new PlayerInfo
            {
                Level = 54,
                PlayerClass = PlayerClasses.Cleric,
                Zone = "templeveeshan"
            };

            var d = service.Parse("Dagarn the Destroyer engages Tzvia!", DateTime.Now, 0);
            Assert.AreEqual("Tzvia", d.FTEPerson);
            Assert.AreEqual("Dagarn the Destroyer", d.NPCName);
            Assert.IsNull(d.GuildName, "An unguilded engager has no guild.");
        }

        [TestMethod]
        public void ParseWithGuild()
        {
            var service = container.Resolve<FTEParser>();

            var d = service.Parse("Klandicar engages Gominola of <Good Guys>!", DateTime.Now, 0);
            Assert.IsNotNull(d);
            Assert.AreEqual("Gominola", d.FTEPerson);
            Assert.AreEqual("Klandicar", d.NPCName);
            Assert.AreEqual("Good Guys", d.GuildName);
        }

        [TestMethod]
        public void ParseWithGuildContainingOf()
        {
            var service = container.Resolve<FTEParser>();

            var d = service.Parse("Dagarn the Destroyer engages Gominola of <Fires of Heaven>!", DateTime.Now, 0);
            Assert.IsNotNull(d);
            Assert.AreEqual("Gominola", d.FTEPerson);
            Assert.AreEqual("Dagarn the Destroyer", d.NPCName);
            Assert.AreEqual("Fires of Heaven", d.GuildName);
        }

        [TestMethod]
        public void ParseIgnoresNonFTELines()
        {
            var service = container.Resolve<FTEParser>();

            Assert.IsNull(service.Parse("Bob shouts, 'Zlandicar engages Gominola of <Good Guys>!'", DateTime.Now, 0));
            Assert.IsNull(service.Parse("Klandicar engages Gominola of Good Guys!", DateTime.Now, 0), "A guild must be in angle brackets.");
            Assert.IsNull(service.Parse("Klandicar engages two people!", DateTime.Now, 0));
            Assert.IsNull(service.Parse("You have been engaged!", DateTime.Now, 0));
        }
    }
}

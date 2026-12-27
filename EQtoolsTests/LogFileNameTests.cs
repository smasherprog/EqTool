using EQTool.ViewModels;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EQtoolsTests
{
    [TestClass]
    public class LogFileNameTests
    {
        public LogFileNameTests()
        {
        }

        [TestMethod]
        public void TestMethod1()
        {
            var playerinfo = ActivePlayer.GetInfoFromString("eqlog_Vasanle_P1999Green.txt");
            Assert.AreEqual("Vasanle", playerinfo.Name);
            Assert.AreEqual(Servers.Green, playerinfo.Server);
            playerinfo = ActivePlayer.GetInfoFromString("eqlog_Vasanle_P1999PVP.txt");
            Assert.AreEqual("Vasanle", playerinfo.Name);
            Assert.AreEqual(Servers.Red, playerinfo.Server);
            playerinfo = ActivePlayer.GetInfoFromString("eqlog_Vasanle_project1999.txt");
            Assert.AreEqual("Vasanle", playerinfo.Name);
            Assert.AreEqual(Servers.Blue, playerinfo.Server);
        }

        [TestMethod]
        public void NewCharacterStartsWithAlertsOn()
        {
            var p = ActivePlayer.GetInfoFromString("eqlog_Vasanle_P1999Green.txt");
            Assert.IsTrue(p.DeathLoopOverlay && p.DeathLoopAudio, "Death loop");
            Assert.IsTrue(p.BardCountTextAlert && p.BardCountAudio, "Bard hit counts");
            Assert.IsTrue(p.AfkAttackedOverlay && p.AfkAttackedAudio, "AFK attacked");
            Assert.IsTrue(p.ChChainOverlay && p.ChChainWarningOverlay && p.ChChainWarningAudio, "CH chain");
        }
    }
}

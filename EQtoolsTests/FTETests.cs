using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    // The built-in FTE Notice trigger, run through the log parser.
    [TestClass]
    public class FTETests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly EQToolSettings settings;
        private readonly List<string> shown = new List<string>();
        private readonly List<string> spoken = new List<string>();

        public FTETests()
        {
            logParser = container.Resolve<LogParser>();
            settings = container.Resolve<EQToolSettings>();
            container.Resolve<LogEvents>().OverlayEvent += (s, e) => shown.Add(e.Text);
            ((TextToSpeachFake)container.Resolve<ITextToSpeach>()).TextToSpeachCallback = text => spoken.Add(text);
        }

        private Trigger Notice => settings.Triggers.Single(a => a.BuiltInId == BuiltInTriggers.FTENoticeBuiltInId);

        private bool HasRuleTimer(string name)
        {
            return container.Resolve<SpellWindowViewModel>().SpellList.OfType<TimerViewModel>().Any(a => a.Name == name);
        }

        [TestMethod]
        [DataRow("Cekenar engages Tzvia!", "Tzvia", "", "Cekenar")]
        [DataRow("Dagarn the Destroyer engages Tzvia!", "Tzvia", "", "Dagarn the Destroyer")]
        [DataRow("Klandicar engages Gominola of <Good Guys>!", "Gominola", " <Good Guys>", "Klandicar")]
        [DataRow("Dagarn the Destroyer engages Gominola of <Fires of Heaven>!", "Gominola", " <Fires of Heaven>", "Dagarn the Destroyer")]
        public void ShowsAndSaysWhoGotFTE(string line, string who, string guild, string npc)
        {
            logParser.Push(line, DateTime.Now);

            CollectionAssert.AreEqual(new[] { $"{who}{guild} FTE {npc}" }, shown);
            CollectionAssert.AreEqual(new[] { $"{who} F T E {npc}" }, spoken);
        }

        [TestMethod]
        [DataRow("Bob shouts, 'Zlandicar engages Gominola of <Good Guys>!'")]
        [DataRow("Klandicar engages Gominola of Good Guys!")]
        [DataRow("Klandicar engages two people!")]
        [DataRow("You have been engaged!")]
        public void IgnoresOtherLines(string line)
        {
            logParser.Push(line, DateTime.Now);

            Assert.IsEmpty(shown);
        }

        // A guild from an earlier FTE must not stick to the next player.
        [TestMethod]
        public void AnUnguildedPlayerAfterAGuildedOneShowsNoGuild()
        {
            logParser.Push("Klandicar engages Gominola of <Good Guys>!", DateTime.Now);
            logParser.Push("Cekenar engages Tzvia!", DateTime.Now);

            CollectionAssert.AreEqual(new[] { "Gominola <Good Guys> FTE Klandicar", "Tzvia FTE Cekenar" }, shown);
        }

        // A rule mob starts its rule timer and still gets the notice, whichever trigger comes first.

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void RuleMobGetsBothTheNoticeAndItsTimer(bool noticeLast)
        {
            player.Player.Server = Servers.Blue;
            if (noticeLast)
            {
                var notice = Notice;
                _ = settings.Triggers.Remove(notice);
                settings.Triggers.Add(notice);
            }
            logParser.Push("Zlandicar engages Tzvia!", DateTime.Now);

            CollectionAssert.AreEqual(new[] { "Tzvia FTE Zlandicar" }, shown);
            Assert.IsTrue(HasRuleTimer("--97% Rule-- Zlandicar"));
        }

        [TestMethod]
        public void SwitchingTheNoticeOffKeepsTheRuleTimer()
        {
            player.Player.Server = Servers.Blue;
            Notice.TriggerEnabled = false;
            logParser.Push("Zlandicar engages Tzvia!", DateTime.Now);

            Assert.IsEmpty(shown);
            Assert.IsTrue(HasRuleTimer("--97% Rule-- Zlandicar"));
        }

        // The flag isn't saved, so an edited trigger has to get it back on load.
        [TestMethod]
        public void AnEditedNoticeStillPassesTheLineOn()
        {
            Notice.Customized = true;
            Notice.PassesLineOn = false;
            _ = EQToolSettingsLoad.SyncBuiltInTriggers(settings);

            Assert.IsTrue(Notice.PassesLineOn);
        }
    }
}
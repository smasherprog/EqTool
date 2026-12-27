using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQtoolsTests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQtoolsTests
{
    // The built-in Root Break trigger, run through the log parser.
    [TestClass]
    public class RootBreakTests : BaseTestClass
    {
        private readonly LogParser logParser;
        private readonly EQToolSettings settings;
        private readonly List<string> shown = new List<string>();
        private readonly List<string> spoken = new List<string>();

        public RootBreakTests()
        {
            logParser = container.Resolve<LogParser>();
            settings = container.Resolve<EQToolSettings>();
            container.Resolve<LogEvents>().OverlayEvent += (s, e) => shown.Add(e.Text);
            ((TextToSpeachFake)container.Resolve<ITextToSpeach>()).TextToSpeachCallback = text => spoken.Add(text);
        }

        [TestMethod]
        [DataRow("Root")]
        [DataRow("Fetter")]
        [DataRow("Enstill")]
        [DataRow("Immobilize")]
        [DataRow("Paralyzing Earth")]
        [DataRow("Grasping Roots")]
        [DataRow("Ensnaring Roots")]
        [DataRow("Enveloping Roots")]
        [DataRow("Engulfing Roots")]
        [DataRow("Engorging Roots")]
        [DataRow("Entrapping Roots")]
        public void EveryRootSpellAlertsOnce(string spell)
        {
            logParser.Push($"Your {spell} spell has worn off.", DateTime.Now);

            CollectionAssert.AreEqual(new[] { $"{spell} has worn off!" }, shown);
            CollectionAssert.AreEqual(new[] { $"{spell} has worn off!" }, spoken);
        }

        [TestMethod]
        public void OtherSpellsGetTheGeneralAlert()
        {
            logParser.Push("Your Clinging Darkness spell has worn off.", DateTime.Now);

            CollectionAssert.AreEqual(new[] { "Clinging Darkness faded" }, shown);
        }

        [TestMethod]
        public void SwitchedOffRootsGetTheGeneralAlert()
        {
            settings.Triggers.Single(a => a.BuiltInId == BuiltInTriggers.RootBreakBuiltInId).TriggerEnabled = false;
            logParser.Push("Your Root spell has worn off.", DateTime.Now);

            CollectionAssert.AreEqual(new[] { "Root faded" }, shown);
        }

        // Settings saved before Root Break existed get it ahead of Spell Worn Off, even an edited one.
        [TestMethod]
        public void ExistingUsersGetItAheadOfSpellWornOff()
        {
            _ = settings.Triggers.RemoveAll(a => a.BuiltInId == BuiltInTriggers.RootBreakBuiltInId);
            settings.Triggers.Single(a => a.BuiltInId == BuiltInTriggers.SpellWornOffBuiltInId).Customized = true;
            Assert.IsTrue(EQToolSettingsLoad.SyncBuiltInTriggers(settings));
            logParser.Push("Your Root spell has worn off.", DateTime.Now);

            CollectionAssert.AreEqual(new[] { "Root has worn off!" }, shown);
        }

        [TestMethod]
        public void NewSettingsKeepTheLibraryOrder()
        {
            var fresh = new EQToolSettings();
            _ = EQToolSettingsLoad.SyncBuiltInTriggers(fresh);

            CollectionAssert.AreEqual(BuiltInTriggers.All().Select(a => a.BuiltInId).ToList(), fresh.Triggers.Select(a => a.BuiltInId).ToList());
        }
    }
}
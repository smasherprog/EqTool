using Autofac;
using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace EQtoolsTests
{
    // A raid mob's AE has its own built-in timer, so its landing message isn't also read as a spell
    // someone cast.
    [TestClass]
    public class ZoneAoeTests : BaseTestClass
    {
        private const string LandsOnYou = "A blast of cold freezes your skin.";
        private const string LandsOnOther = "Joe's skin freezes.";

        private List<string> SpellsSeen(string zone, string line)
        {
            var seen = new List<string>();
            var logEvents = container.Resolve<LogEvents>();
            logEvents.SpellCastOnYouEvent += (s, e) => seen.Add(e.Spell.name);
            logEvents.SpellCastOnOtherEvent += (s, e) => seen.Add(e.TargetName);
            player.Player.Zone = zone;
            container.Resolve<LogParser>().Push(line, DateTime.Now);
            return seen;
        }

        [TestMethod]
        [DataRow(LandsOnYou)]
        [DataRow(LandsOnOther)]
        public void AnAoeInItsZoneIsNotAnOrdinarySpell(string line)
        {
            Assert.IsEmpty(SpellsSeen("templeveeshan", line));
        }

        [TestMethod]
        [DataRow(LandsOnYou)]
        [DataRow(LandsOnOther)]
        public void TheSameMessageInAnotherZoneIsAnOrdinarySpell(string line)
        {
            Assert.HasCount(1, SpellsSeen("commons", line));
        }

        [TestMethod]
        public void AZoneWithoutZoneInfoHasNoAoes()
        {
            player.Player.Zone = "notazone";
            var spell = container.Resolve<EQSpells>().AllSpells["Wave of Cold"];

            Assert.IsFalse(container.Resolve<SpellDurations>().IsZoneAOE(new List<Spell> { spell }));
        }
    }
}

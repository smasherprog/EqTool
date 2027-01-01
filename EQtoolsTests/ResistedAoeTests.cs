using Autofac;
using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace EQtoolsTests
{
    // Resisting an area effect shows it was just cast, so its timer starts then too. The Resist
    // trigger matches the same line, and comes first.
    [TestClass]
    public class ResistedAoeTests : BaseTestClass
    {
        private static readonly Regex ResistLine = new Regex("You resist the [^|)]+ spell!");

        public static IEnumerable<object[]> TriggersStartedByAResist()
        {
            return BuiltInTriggers.All()
                .Where(a => a.Timer != null && a.Timer.ShowInOverlay && ResistLine.IsMatch(a.SearchText))
                .Select(a => new object[] { a.TriggerName, a.Zone, ResistLine.Match(a.SearchText).Value });
        }

        [TestMethod]
        [DynamicData(nameof(TriggersStartedByAResist))]
        public void AResistStartsTheTimerAndIsStillShown(string triggerName, string zone, string line)
        {
            var logEvents = container.Resolve<LogEvents>();
            var bars = new List<string>();
            var shown = new List<string>();
            logEvents.TimerBarEvent += (s, e) => bars.Add(e.Name);
            logEvents.OverlayEvent += (s, e) => shown.Add(e.Text);
            var trigger = container.Resolve<EQToolSettings>().Triggers.Single(a => a.TriggerName == triggerName);
            if (!string.IsNullOrEmpty(zone))
            {
                player.Player.Zone = zone;
            }

            container.Resolve<LogParser>().Push(line, DateTime.Now);

            CollectionAssert.AreEqual(new[] { trigger.Timer.TimerName }, bars);
            Assert.IsTrue(shown.Any(a => a.StartsWith("Resisted: ")), "The resist itself should still show.");
        }
    }
}

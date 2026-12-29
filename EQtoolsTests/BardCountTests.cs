using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;

namespace EQtoolsTests
{
    [TestClass]
    public class BardCountTests : BaseTestClass
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1, 12, 0, 0);
        private readonly LogParser logParser;
        private readonly ConcurrentQueue<string> shown = new ConcurrentQueue<string>();

        public BardCountTests()
        {
            logParser = container.Resolve<LogParser>();
            player.Player.PlayerClass = PlayerClasses.Bard;
            player.Player.BardCountTextAlert = true;
            container.Resolve<LogEvents>().OverlayEvent += (s, e) =>
            {
                if (e.Text.Contains(" Total"))
                {
                    shown.Enqueue(e.Text);
                }
            };
        }

        private void Push(string line, int times = 1, int second = 0)
        {
            for (var i = 0; i < times; i++)
            {
                logParser.Push(line, Start.AddSeconds(second));
            }
        }

        private void AssertShown(params string[] expected)
        {
            Thread.Sleep(2500);
            CollectionAssert.AreEquivalent(expected, shown.ToArray());
        }

        [TestMethod]
        public void CountsHitsAndResistsAcrossASecondBoundary()
        {
            Push("a death beetle winces.", 3);
            Push("a death beetle winces.", 2, second: 1);
            Push("Your target resisted the Chords of Dissonance spell.", second: 1);
            AssertShown("6 Total | 5 Hits | 1 Resist");
        }

        [TestMethod]
        public void CountsTwistedSongsSeparately()
        {
            Push("a death beetle winces.", 4);
            Push("a death beetle is bound by silver strands of music.", 3, second: 1);
            Push("Your target resisted the Selo`s Assonant Strane spell.", second: 1);
            AssertShown("4 Total | 4 Hits", "Selo's Assonant Strane: 4 Total | 3 Hits | 1 Resist");
        }

        [TestMethod]
        public void CountsEachPulseSeparately()
        {
            Push("a death beetle winces.", 3);
            Push("a death beetle winces.", 2, second: 3);
            AssertShown("3 Total | 3 Hits", "2 Total | 2 Hits");
        }

        [TestMethod]
        public void NamesTheSongWhenEverythingResisted()
        {
            Push("Your target resisted the Denon`s Disruptive Discord spell.", 2);
            AssertShown("Denon's Disruptive Discord: 2 Total | 2 Resists");
        }

        [TestMethod]
        public void IgnoresLinesThatAreNotASong()
        {
            Push("Bob winces.");
            Push("Bob says, 'a rat is bound in chords of music.'", 2);
            Push("Your target resisted the Concussion spell.");
            AssertShown();
        }

        // From a Dain fight, where these two shamans kept showing up as a song with 2 hits.
        [TestMethod]
        public void IgnoresPlayers()
        {
            Push("Phartnado winces.");
            Push("Twotonne winces.", second: 1);
            AssertShown();
        }

        [TestMethod]
        public void CountsMobsButNotThePlayersAmongThem()
        {
            Push("a death beetle winces.", 2);
            Push("Phartnado winces.");
            Push("Lodizal winces.");
            Push("a mob that is not in the npc list winces.");
            AssertShown("4 Total | 4 Hits");
        }

        [TestMethod]
        public void IgnoresOtherClasses()
        {
            player.Player.PlayerClass = PlayerClasses.Shaman;
            Push("Bob winces.", 3);
            AssertShown();
        }

        [TestMethod]
        public void CountsEverySongInTheTable()
        {
            var messages = BardCountHandler.LandedMessages.Values.Distinct().ToList();
            foreach (var message in messages)
            {
                Push("a death beetle" + (message.StartsWith("'") ? "" : " ") + message, 2);
            }
            Thread.Sleep(2500);
            Assert.HasCount(messages.Count, shown);
            Assert.IsTrue(shown.All(a => a.EndsWith("2 Total | 2 Hits")));
        }

        // The table has to match the spell file: every area song a bard gets, its message, and
        // whether any other spell uses that message.
        [TestMethod]
        public void TableMatchesTheSpellFile()
        {
            const int name = 1, castOnOther = 7, targetType = 98, bardLevel = 104 + (int)PlayerClasses.Bard;
            var spells = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "spells_us.txt"))
                .Select(a => a.Split('^'))
                .Where(a => a.Length > bardLevel)
                .ToList();
            var songs = spells
                .Where(a => int.Parse(a[bardLevel]) <= 60
                    && (a[targetType] == ((int)SpellType.PointBlankAreaofEffect).ToString() || a[targetType] == ((int)SpellType.TargetedAreaofEffect).ToString()))
                .Select(a => (Name: a[name].Replace('`', '\''), Message: a[castOnOther].Trim()))
                .Distinct()
                .ToList();

            CollectionAssert.AreEquivalent(BardCountHandler.LandedMessages.Select(a => (a.Key, a.Value)).ToList(), songs);

            var shared = songs.Select(a => a.Message).Distinct()
                .Where(m => spells.Where(a => a[castOnOther].Trim() == m).Select(a => a[name]).Distinct().Count() > 1)
                .ToList();
            CollectionAssert.AreEquivalent(BardCountHandler.SharedMessages.ToList(), shared);

            // no other spell message may be taken for a song's just because it ends the same way
            const int castOnYou = 6, fades = 8;
            var mistaken = spells
                .SelectMany(a => new[] { a[castOnYou].Trim(), "a rat" + a[castOnOther].TrimEnd(), a[fades].Trim() })
                .Where(line => BardCountHandler.GetLandedMessage(line) is string m && line != "a rat" + (m.StartsWith("'") ? "" : " ") + m)
                .Distinct()
                .ToList();
            Assert.IsEmpty(mistaken, string.Join(", ", mistaken));
        }
    }
}

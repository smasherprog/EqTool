using Autofac;
using EQTool.Models;
using EQTool.Services;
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
    public class ZzTempBardReplay : BaseTestClass
    {
        [TestMethod]
        [DataRow("Johnbox")]
        [DataRow("Vasanlia")]
        public void Replay(string name)
        {
            var parser = container.Resolve<LogParser>();
            player.Player.PlayerClass = PlayerClasses.Bard;
            player.Player.BardCountTextAlert = true;
            var shown = new ConcurrentQueue<string>();
            container.Resolve<LogEvents>().OverlayEvent += (s, e) => { if (e.Text.Contains(" Total")) { shown.Enqueue(e.Text); } };
            string[] lines;
            using (var stream = new FileStream(@"D:\Everquest\Logs\eqlog_" + name + "_P1999Green.txt", FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
            {
                lines = reader.ReadToEnd().Split('\n').Select(a => a.TrimEnd('\r'))
                    .Where(a => a.EndsWith(" winces.") || a.EndsWith(" begins to cast a spell.") || (a.Contains("] Your target resisted the ") && (a.Contains("Chords of Dissonance") || a.Contains("Denon`s Di")))).ToArray();
            }
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var line in lines) { parser.Push(line); }
            var pushed = clock.ElapsedMilliseconds;
            Thread.Sleep(3500);
            Console.WriteLine($"REPLAY {name}: lines={lines.Length} pushedInMs={pushed} alerts={shown.Count} :: " + string.Join("; ", shown.GroupBy(a => a).OrderByDescending(a => a.Count()).Select(a => a.Count() + "x " + a.Key)));
        }
    }
}

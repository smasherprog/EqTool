using Autofac;
using EQTool.Models;
using EQTool.Services;
using EQTool.Services.IO;
using EQTool.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Threading;

namespace EQtoolsTests
{
    // pigparse started after the character zoned in: the zone comes from the log's earlier lines.
    [TestClass]
    public class LastZoneTests : BaseTestClass
    {
        private readonly string folder = Directory.CreateTempSubdirectory("pigparse").FullName;
        private string LogPath => Path.Combine(folder, "eqlog_Tester_P1999Green.txt");

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(folder, true);
        }

        private static string LogLine(DateTime time, string message)
        {
            return "[" + time.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture) + "] " + message;
        }

        private void WriteLog(params string[] messages)
        {
            File.WriteAllLines(LogPath, messages.Select(a => LogLine(DateTime.Now.AddMinutes(-30), a)));
        }

        [TestMethod]
        public void FindsTheLastZoneEntered()
        {
            WriteLog("You have entered Temple of Veeshan.", "You have entered Dragon Necropolis.", "Zlandicar engages Tester!");

            Assert.AreEqual("necropolis", LastZoneFinder.Find(LogPath));
        }

        [TestMethod]
        public void FindsTheZoneFromAWho()
        {
            WriteLog("You have entered Temple of Veeshan.", "There is 1 player in Dragon Necropolis.", "There are 800 players in EverQuest.");

            Assert.AreEqual("necropolis", LastZoneFinder.Find(LogPath));
        }

        [TestMethod]
        public void FindsAZoneFarBackInTheLog()
        {
            var fight = Enumerable.Repeat("Zlandicar hits YOU for 283 points of damage.", 20000);
            WriteLog(new[] { "You have entered Dragon Necropolis." }.Concat(fight).ToArray());

            Assert.IsGreaterThan(1024 * 1024, new FileInfo(LogPath).Length);
            Assert.AreEqual("necropolis", LastZoneFinder.Find(LogPath));
        }

        // the zone line can fall anywhere across the edge between two chunks
        [TestMethod]
        public void FindsAZoneLineSplitBetweenChunks()
        {
            var zone = LogLine(DateTime.Now, "You have entered Dragon Necropolis.") + "\r\n";
            for (var after = (256 * 1024) - zone.Length; after <= 256 * 1024; after += 7)
            {
                File.WriteAllText(LogPath, new string('x', 100) + "\r\n" + zone + new string('x', after));
                Assert.AreEqual("necropolis", LastZoneFinder.Find(LogPath), $"{after} bytes after the line");
            }
        }

        [TestMethod]
        public void FindsNothingInALogThatNamesNoZone()
        {
            WriteLog("Bob tells the guild, 'You have entered Dragon Necropolis.'", "You have entered an Arena (PvP) area.");

            Assert.IsNull(LastZoneFinder.Find(LogPath));
            Assert.IsNull(LastZoneFinder.Find(LogPath + ".missing"));
        }

        [TestMethod]
        public void AKnownCharacterMovesToTheZoneInItsLog()
        {
            WriteLog("You have entered Dragon Necropolis.");
            var settings = container.Resolve<EQToolSettings>();
            settings.EqLogDirectory = folder;
            settings.Players.Add(new PlayerInfo { Name = "Tester", Server = EQToolShared.Enums.Servers.Green, Zone = "freportw" });

            _ = player.Update(container.Resolve<IAppDispatcher>());

            Assert.AreEqual("Tester", player.Player.Name);
            Assert.AreEqual("necropolis", player.Player.Zone);
        }

        // Nothing is stood in for here but the window: a real log file, the parser's own polling
        // and the handler's own timer.
        [TestMethod]
        public void InOutCallsWorkWhenPigparseStartsAfterZoningIn()
        {
            WriteLog("You have entered Dragon Necropolis.");
            container.Resolve<EQToolSettings>().EqLogDirectory = folder;
            using var shown = new BlockingCollection<string>();
            container.Resolve<LogEvents>().InOutBannerEvent += (s, e) => shown.Add(e.Text);

            LogParser logParser = null;
            Dispatcher dispatcher = null;
            using var started = new ManualResetEventSlim();
            var ui = new Thread(() =>
            {
                dispatcher = Dispatcher.CurrentDispatcher;
                logParser = container.Resolve<LogParser>();
                started.Set();
                Dispatcher.Run();
            });
            ui.SetApartmentState(ApartmentState.STA);
            ui.Start();
            try
            {
                Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(20)));
                Assert.IsTrue(SpinWait.SpinUntil(() => player.Player?.Name == "Tester", TimeSpan.FromSeconds(10)));
                // let it reach the end of the log, so the next lines are new ones
                Thread.Sleep(500);
                File.AppendAllLines(LogPath, new[]
                {
                    LogLine(DateTime.Now, "You resist the Stun Breath spell!"),
                    LogLine(DateTime.Now, "You flee in terror.")
                });

                Assert.IsTrue(shown.TryTake(out var text, TimeSpan.FromSeconds(10)), "No call was made.");
                Assert.AreEqual("IN 7", text);
            }
            finally
            {
                logParser?.Dispose();
                dispatcher?.InvokeShutdown();
                ui.Join();
            }
        }
    }
}

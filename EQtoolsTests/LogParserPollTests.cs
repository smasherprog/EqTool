using Autofac;
using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace EQtoolsTests
{
    // These run on the parser's own timer and real files, because the timer is what is being tested.
    [TestClass]
    public class LogParserPollTests : BaseTestClass
    {
        private readonly string logFolder = Directory.CreateTempSubdirectory("pigparse-poll-").FullName;
        private readonly ConcurrentQueue<string> linesSeen = new ConcurrentQueue<string>();
        private LogParser logParser;
        private int folderChecks = 0;

        private string LogFor(string name)
        {
            return Path.Combine(logFolder, $"eqlog_{name}_P1999Green.txt");
        }

        private void Append(string name, params string[] messages)
        {
            var date = DateTime.Now.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture);
            File.AppendAllLines(LogFor(name), messages.Select(a => $"[{date}] {a}"));
        }

        private void StartReading()
        {
            container.Resolve<EQToolSettings>().EqLogDirectory = logFolder;
            container.Resolve<LogEvents>().LineEvent += (s, e) => linesSeen.Enqueue(e.Line);
            // every folder check sets the player again, even when it is still the same one
            player.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(player.Player))
                {
                    _ = Interlocked.Increment(ref folderChecks);
                }
            };
            logParser = container.Resolve<LogParser>();
        }

        private static void WaitFor(Func<bool> condition, string what)
        {
            Assert.IsTrue(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(10)), $"Timed out waiting for {what}");
        }

        [TestCleanup]
        public void Cleanup()
        {
            logParser?.Dispose();
            try
            {
                Directory.Delete(logFolder, true);
            }
            catch (IOException)
            {
                // a poll that was already running still has the log open; the temp folder can stay
            }
        }

        [TestMethod]
        public void LogIsReadMoreOftenThanTheFolderIsChecked()
        {
            Append("Pigy", "You have entered East Commonlands.");
            StartReading();
            WaitFor(() => linesSeen.Contains("You have entered East Commonlands."), "the first line");

            // each line is only written once the one before it was read, so each needs a read of its own
            const int lineCount = 20;
            var checksBefore = Volatile.Read(ref folderChecks);
            for (var i = 0; i < lineCount; i++)
            {
                var line = $"Poll test line {i}";
                Append("Pigy", line);
                WaitFor(() => linesSeen.Contains(line), line);
            }

            Assert.IsLessThanOrEqualTo(lineCount / 2, Volatile.Read(ref folderChecks) - checksBefore);
        }

        [TestMethod]
        public void SwitchingCharactersIsStillNoticed()
        {
            Append("Pigy", "You have entered East Commonlands.");
            StartReading();
            WaitFor(() => player.Player?.Name == "Pigy" && linesSeen.Contains("You have entered East Commonlands."), "the first character");

            Append("Smasher", "Welcome to EverQuest!", "You have entered The Wakening Lands.");
            WaitFor(() => player.Player?.Name == "Smasher" && linesSeen.Contains("You have entered The Wakening Lands."), "the second character");

            Append("Smasher", "Poll test line");
            WaitFor(() => linesSeen.Contains("Poll test line"), "a line from the second character");
            CollectionAssert.AreEqual(new[]
            {
                "You have entered East Commonlands.",
                "Welcome to EverQuest!",
                "You have entered The Wakening Lands.",
                "Poll test line"
            }, linesSeen.ToArray());
        }
    }
}

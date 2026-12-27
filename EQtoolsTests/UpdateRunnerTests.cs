using Autofac;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class UpdateRunnerTests : BaseTestClass
    {
        private static readonly TimeSpan Away = TimeSpan.FromMinutes(11);
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly UpdateRunner updateRunner;

        public UpdateRunnerTests()
        {
            spellWindowViewModel = container.Resolve<SpellWindowViewModel>();
            updateRunner = container.Resolve<UpdateRunner>();
            // stops its own timer, so that no test asks GitHub for an update
            updateRunner.Dispose();
        }

        private void AddTimer(string name)
        {
            spellWindowViewModel.TryAdd(new TimerViewModel
            {
                GroupName = "Custom Timer",
                Name = name,
                TotalDuration = TimeSpan.FromMinutes(30),
                TotalRemainingDuration = TimeSpan.FromMinutes(30)
            });
        }

        [TestMethod]
        public void BoatsDoNotCountAsRunningTimers()
        {
            Assert.IsGreaterThan(1, spellWindowViewModel.SpellList.OfType<BoatViewModel>().Count());

            Assert.IsTrue(updateRunner.TryStartCheck(Away, DateTime.Now));
        }

        [TestMethod]
        public void RollTimersFromTheServerDoNotCountAsRunningTimers()
        {
            AddTimer("Ring 8 Roll Timer");
            AddTimer("Scout Charisa Timer (UNKNOWN)");
            AddTimer("one");
            Assert.IsTrue(updateRunner.TryStartCheck(Away, DateTime.Now));
        }

        [TestMethod]
        public void RunningTimersHoldOffTheCheck()
        {
            AddTimer("one");
            AddTimer("two");
            Assert.IsFalse(updateRunner.TryStartCheck(Away, DateTime.Now));

            _ = spellWindowViewModel.SpellList.Remove(spellWindowViewModel.SpellList.Single(a => a.Name == "two"));
            Assert.IsTrue(updateRunner.TryStartCheck(Away, DateTime.Now));
        }

        [TestMethod]
        public void OnlyChecksWhileThePlayerIsAway()
        {
            Assert.IsFalse(updateRunner.TryStartCheck(TimeSpan.FromMinutes(9), DateTime.Now));

            container.Resolve<LogParser>().Push("You have become better at Meditate! (100)", DateTime.Now);
            Assert.IsFalse(updateRunner.TryStartCheck(Away, DateTime.Now));
            Assert.IsTrue(updateRunner.TryStartCheck(Away, DateTime.Now.AddMinutes(11)));
        }

        [TestMethod]
        public void ChecksAtMostOnceAnHour()
        {
            var now = DateTime.Now;
            Assert.IsTrue(updateRunner.TryStartCheck(Away, now));
            Assert.IsFalse(updateRunner.TryStartCheck(Away, now.AddMinutes(59)));
            Assert.IsTrue(updateRunner.TryStartCheck(Away, now.AddMinutes(61)));
        }
    }
}

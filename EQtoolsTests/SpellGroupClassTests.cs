using Autofac;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class SpellGroupClassTests : BaseTestClass
    {
        private static SpellViewModel PlayerSpell(string spell, string target, PlayerClasses targetClass)
        {
            return new SpellViewModel
            {
                Name = spell,
                GroupName = target,
                IsTargetPlayer = true,
                TargetClass = targetClass,
                TotalDuration = TimeSpan.FromMinutes(6),
                TotalRemainingDuration = TimeSpan.FromMinutes(6)
            };
        }

        [TestMethod]
        public void GroupedByPlayer_ShowsTheClass()
        {
            var vm = container.Resolve<SpellWindowViewModel>();
            vm.TryAdd(PlayerSpell("Riotous Health", "Tonkotsu", PlayerClasses.Warrior));
            vm.TryAdd(PlayerSpell("Focus of Spirit", "Tonkotsu", PlayerClasses.Warrior));
            vm.UpdateSpells(100);

            var rows = vm.SpellList.OfType<SpellViewModel>().Where(a => a.GroupName == "Tonkotsu").ToList();
            Assert.HasCount(2, rows);
            Assert.IsTrue(rows.All(a => a.GroupClassString == "Warrior"));
        }

        [TestMethod]
        public void GroupedBySpell_ShowsNoClass()
        {
            var vm = container.Resolve<SpellWindowViewModel>();
            vm.TryAdd(PlayerSpell("Call of the Predator", "Xerowolf", PlayerClasses.Ranger));
            vm.TryAdd(PlayerSpell("Call of the Predator", "Lilshidder", PlayerClasses.Warrior));
            vm.TryAdd(PlayerSpell("Call of the Predator", "Ruelian", PlayerClasses.Cleric));
            // three players but one spell: the window switches to grouping by spell
            vm.UpdateSpells(100);

            var rows = vm.SpellList.OfType<SpellViewModel>().Where(a => a.GroupName == "Call of the Predator").ToList();
            Assert.HasCount(3, rows);
            Assert.IsTrue(rows.All(a => a.GroupClassString == string.Empty));
            Assert.AreEqual("Ranger", rows.Single(a => a.Name == "Xerowolf").TargetClassString);
        }

        [TestMethod]
        public void SpellAddedWhileGroupedBySpell_ShowsNoClass()
        {
            var vm = container.Resolve<SpellWindowViewModel>();
            vm.TryAdd(PlayerSpell("Call of the Predator", "Xerowolf", PlayerClasses.Ranger));
            vm.TryAdd(PlayerSpell("Call of the Predator", "Lilshidder", PlayerClasses.Warrior));
            vm.UpdateSpells(100);

            vm.TryAdd(PlayerSpell("Call of the Predator", "Ruelian", PlayerClasses.Cleric));

            var added = vm.SpellList.OfType<SpellViewModel>().Single(a => a.Name == "Ruelian");
            Assert.AreEqual("Call of the Predator", added.GroupName);
            Assert.AreEqual(string.Empty, added.GroupClassString);
        }
    }
}

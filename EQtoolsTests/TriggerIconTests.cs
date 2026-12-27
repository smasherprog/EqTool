using Autofac;
using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace EQtoolsTests
{
    // Opening the settings window makes a TriggerViewModel for every trigger, on the same trigger
    // objects the log lines fire, so making one must not change the icon a timer shows.
    [TestClass]
    public class TriggerIconTests : BaseTestClass
    {
        private readonly EQToolSettings settings;
        private readonly EQSpells spells;

        public TriggerIconTests()
        {
            settings = container.Resolve<EQToolSettings>();
            spells = container.Resolve<EQSpells>();
        }

        private TriggerViewModel Edit(Trigger trigger)
        {
            return new TriggerViewModel(trigger, settings, container.Resolve<EQToolSettingsLoad>(), spells);
        }

        [TestMethod]
        public void OpeningSettingsKeepsEveryBuiltInIcon()
        {
            var timers = settings.Triggers.Where(a => a.Timer != null && a.Timer.IsEnabled).ToList();
            Assert.IsNotEmpty(timers);
            foreach (var trigger in timers)
            {
                var icon = trigger.Timer.IconName;
                var editor = Edit(trigger);

                Assert.AreEqual(icon, trigger.Timer.IconName, trigger.TriggerName);
                // the dropdown shows the icon the timer uses
                Assert.AreSame(spells.AllSpells[icon], editor.SelectedIcon, trigger.TriggerName);
                Assert.Contains(editor.SelectedIcon, editor.IconOptions, trigger.TriggerName);
            }
        }

        [TestMethod]
        [DataRow("")]
        [DataRow(null)]
        [DataRow("No Such Spell")]
        public void MissingIconShowsTheDefault(string icon)
        {
            var trigger = settings.Triggers.First(a => a.Timer != null && a.Timer.IsEnabled);
            trigger.Timer.IconName = icon;
            var editor = Edit(trigger);

            Assert.AreEqual("Feign Death", editor.SelectedIcon.name);
            Assert.Contains(editor.SelectedIcon, editor.IconOptions);
            Assert.AreEqual(icon, trigger.Timer.IconName);
        }

        [TestMethod]
        public void PickingAnIconChangesTheTrigger()
        {
            var trigger = settings.Triggers.First(a => a.Timer != null && a.Timer.IsEnabled);
            var editor = Edit(trigger);
            var picked = editor.IconOptions.First(a => a != editor.SelectedIcon);

            editor.SelectedIcon = picked;
            Assert.AreEqual(picked.name, trigger.Timer.IconName);
            Assert.AreSame(picked, editor.SelectedIcon);

            // a dropdown sets this while it is being torn down
            editor.SelectedIcon = null;
            Assert.AreEqual(picked.name, trigger.Timer.IconName);
        }

        [TestMethod]
        public void EachPictureIsOfferedOnce()
        {
            foreach (var trigger in settings.Triggers.Where(a => a.Timer != null && a.Timer.IsEnabled))
            {
                var options = Edit(trigger).IconOptions;
                Assert.HasCount(options.Count, options.Select(a => a.spell_icon).Distinct().ToList(), trigger.TriggerName);
            }
        }
    }
}

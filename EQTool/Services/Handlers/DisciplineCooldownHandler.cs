using EQTool.Models;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;


namespace EQTool.Services.Handlers
{
    public class DisciplineCooldownHandler : BaseHandler
    {
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly EQSpells spells;

        public DisciplineCooldownHandler(EQSpells spells, SpellWindowViewModel spellWindowViewModel, BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            this.spellWindowViewModel = spellWindowViewModel;
            logEvents.DisciplineCooldownEvent += LogEvents_DisciplineCooldownEvent;
            this.spells = spells;
        }

        private void LogEvents_DisciplineCooldownEvent(object sender, DisciplineCooldownEvent discCooldownEvent)
        {
            var spellname = "Feign Death";
            spells.AllSpells.TryGetValue(spellname, out var spell);
            var isNamed = !string.IsNullOrEmpty(discCooldownEvent.DisciplineName);
            spellWindowViewModel.UpdateYourDisciplineCooldown(new TimerViewModel
            {
                PercentLeft = 100,
                // your own group is cleared when you change characters
                GroupName = EQSpells.SpaceYou,
                Name = isNamed ? $"{discCooldownEvent.DisciplineName} Cooldown" : "Discipline Cooldown",
                SpellName = isNamed ? discCooldownEvent.DisciplineName : null,
                Rect = spell.Rect,
                Icon = spell.SpellIcon,
                TotalDuration = TimeSpan.FromSeconds(discCooldownEvent.TotalTimerSeconds),
                TotalRemainingDuration = TimeSpan.FromSeconds(discCooldownEvent.TotalTimerSeconds),
                UpdatedDateTime = DateTime.Now,
                ProgressBarColor = Brushes.DarkSeaGreen
            }, isNamed);
        }
    }
}

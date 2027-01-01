using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;

namespace EQTool.ViewModels.SettingsComponents
{
    // One spell in the Spells settings tab.
    public class SpellColorViewModel
    {
        public SpellColorViewModel(Spell spell, SpellColorOverride colors)
        {
            Spell = spell;
            Preview = new SpellViewModel
            {
                Name = spell.name,
                SpellName = spell.name,
                BenefitDetriment = DefaultColorKind(spell),
                ColorOverride = colors
            };
        }

        public Spell Spell { get; }

        // The spell's row as the Triggers window colors it.
        public SpellViewModel Preview { get; }

        // Which default color SpellHandlerService gives the spell's row.
        private static SpellBenefitDetriment DefaultColorKind(Spell spell)
        {
            if (SpellHandlerService.SpellsThatNeedCounts.Contains(spell.name))
            {
                return SpellBenefitDetriment.Detrimental;
            }
            if (P99Disciplines.IsDiscipline(spell.name))
            {
                return SpellBenefitDetriment.Discpline;
            }
            return SpellDurations.HasDuration(spell) ? spell.benefit_detriment : SpellBenefitDetriment.Cooldown;
        }
    }

    // The Spells settings tab: the colors of each spell's rows in the Triggers window.
    public class SettingsSpellsViewModel : INotifyPropertyChanged
    {
        private readonly EQSpells eqSpells;
        private readonly EQToolSettings settings;
        private readonly EQToolSettingsLoad toolSettingsLoad;
        private readonly SpellWindowViewModel spellWindowViewModel;

        public SettingsSpellsViewModel(EQSpells eqSpells, EQToolSettings settings, EQToolSettingsLoad toolSettingsLoad, SpellWindowViewModel spellWindowViewModel)
        {
            this.eqSpells = eqSpells;
            this.settings = settings;
            this.toolSettingsLoad = toolSettingsLoad;
            this.spellWindowViewModel = spellWindowViewModel;
            Classes = Enum.GetValues<PlayerClasses>()
                .Select(a => new BoolStringClass { TheText = a == PlayerClasses.ShadowKnight ? "Shadow Knight" : a.ToString(), TheValue = a })
                .ToList();
            Classes.ForEach(a => a.PropertyChanged += (s, e) => Spells?.Refresh());
        }

        // Null until Load finds some spells.
        public ListCollectionView Spells { get; private set; }
        public bool HasNoSpells => Spells == null;

        // Only the checked classes' spells are listed, or every spell when none is checked. Other is for the
        // spells no class can cast, such as those of NPCs and items.
        public List<BoolStringClass> Classes { get; }

        private string _SearchText = string.Empty;
        public string SearchText
        {
            get => _SearchText;
            set
            {
                _SearchText = value ?? string.Empty;
                OnPropertyChanged();
                Spells?.Refresh();
            }
        }

        private bool _OnlyChanged;
        public bool OnlyChanged
        {
            get => _OnlyChanged;
            set
            {
                _OnlyChanged = value;
                OnPropertyChanged();
                Spells?.Refresh();
            }
        }

        // Call when the tab opens, not before: the spells come from the EverQuest folder, which isn't
        // set yet the first time pigparse runs.
        public void Load()
        {
            if (Spells != null)
            {
                return;
            }
            var rows = eqSpells.AllSpells.Values
                // the spell file has an entry with no name
                .Where(a => !string.IsNullOrWhiteSpace(a.name) && ShowsInTriggersWindow(a))
                .OrderBy(a => a.name, StringComparer.OrdinalIgnoreCase)
                .Select(a => new SpellColorViewModel(a, settings.SpellColors.FirstOrDefault(b => IsFor(b, a))))
                .ToList();
            if (rows.Count == 0)
            {
                return;
            }
            Spells = new ListCollectionView(rows) { Filter = a => IsListed((SpellColorViewModel)a) };
            OnPropertyChanged(nameof(Spells));
            OnPropertyChanged(nameof(HasNoSpells));
        }

        public void SetBarColor(SpellColorViewModel row, MediaColor color)
        {
            Change(row, a => a.BarColor = UnlessDefault(color, row.Preview.ProgressBarColor));
        }

        public void SetTextColor(SpellColorViewModel row, MediaColor color)
        {
            Change(row, a => a.TextColor = UnlessDefault(color, BaseTriggerViewModel.DefaultTextBrush));
        }

        private static string UnlessDefault(MediaColor color, SolidColorBrush defaultBrush)
        {
            return color == defaultBrush.Color ? null : color.ToString();
        }

        public void Reset(SpellColorViewModel row)
        {
            _ = settings.SpellColors.RemoveAll(a => IsFor(a, row.Spell));
            Save(row, null);
        }

        private void Change(SpellColorViewModel row, Action<SpellColorOverride> change)
        {
            var colors = settings.SpellColors.FirstOrDefault(a => IsFor(a, row.Spell));
            if (colors == null)
            {
                colors = new SpellColorOverride { SpellName = row.Spell.name };
                settings.SpellColors.Add(colors);
            }
            change(colors);
            if (colors.BarColor == null && colors.TextColor == null)
            {
                Reset(row);
                return;
            }
            Save(row, colors);
        }

        private void Save(SpellColorViewModel row, SpellColorOverride colors)
        {
            row.Preview.ColorOverride = colors;
            spellWindowViewModel.RefreshSpellColors();
            toolSettingsLoad.Save(settings);
            if (OnlyChanged)
            {
                Spells.Refresh();
            }
        }

        private bool IsListed(SpellColorViewModel row)
        {
            return (!OnlyChanged || row.Preview.HasColorOverride)
                && (!Classes.Any(a => a.IsChecked) || Classes.Any(a => a.IsChecked && IsCastBy(row.Spell, a.TheValue)))
                && row.Spell.name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsCastBy(Spell spell, PlayerClasses playerClass)
        {
            var classes = spell.Classes.Where(a => a.Value <= P99Disciplines.MaxLevel && a.Key != PlayerClasses.Other).Select(a => a.Key);
            return playerClass == PlayerClasses.Other ? !classes.Any() : classes.Contains(playerClass);
        }

        private static bool IsFor(SpellColorOverride colors, Spell spell)
        {
            return string.Equals(colors.SpellName, spell.name, StringComparison.OrdinalIgnoreCase);
        }

        // Nukes, gates and the like never get a row, so there is nothing to color. See SpellHandlerService.Handle.
        private static bool ShowsInTriggersWindow(Spell spell)
        {
            return SpellDurations.HasDuration(spell)
                || P99Disciplines.IsDiscipline(spell.name)
                || SpellHandlerService.SpellsThatNeedCounts.Contains(spell.name)
                || SpellHandlerService.SpellsThatNeedTimers.Contains(spell.name, StringComparer.OrdinalIgnoreCase);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

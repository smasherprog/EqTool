using Autofac;
using EQTool.Models;
using EQTool.Services.Handlers;
using EQTool.ViewModels;
using EQTool.ViewModels.SettingsComponents;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;

namespace EQtoolsTests
{
    [TestClass]
    public class SpellColorTests : BaseTestClass
    {
        private readonly EQSpells spells;
        private readonly EQToolSettings settings;
        private readonly SpellWindowViewModel spellWindow;
        private readonly SpellHandlerService spellHandler;
        private readonly SettingsSpellsViewModel spellsTab;

        public SpellColorTests()
        {
            spells = container.Resolve<EQSpells>();
            settings = container.Resolve<EQToolSettings>();
            spellWindow = container.Resolve<SpellWindowViewModel>();
            spellHandler = container.Resolve<SpellHandlerService>();
            spellsTab = container.Resolve<SettingsSpellsViewModel>();
        }

        private void Land(string spell, string target)
        {
            spellHandler.Handle(spells.AllSpells[spell], target, 0, DateTime.Now, true);
        }

        private List<BaseTriggerViewModel> Rows(string spell)
        {
            return spellWindow.SpellList.Where(a => a.SpellName == spell).ToList();
        }

        private SpellColorViewModel TabRow(string spell)
        {
            spellsTab.Load();
            return spellsTab.Spells.SourceCollection.Cast<SpellColorViewModel>().Single(a => a.Spell.name == spell);
        }

        private void SetColors(string spell, MediaColor bar, MediaColor text)
        {
            spellsTab.SetBarColor(TabRow(spell), bar);
            spellsTab.SetTextColor(TabRow(spell), text);
        }

        private static void AssertColors(BaseTriggerViewModel row, MediaColor bar, MediaColor text)
        {
            Assert.AreEqual(bar, row.BarBrush.Color, $"bar color of {row.Name}");
            Assert.AreEqual(text, row.TextBrush.Color, $"text color of {row.Name}");
        }

        [TestMethod]
        public void WithoutAnOverride_DefaultColorsAreKept()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);
            Land("Turgur's Insects", " Tunare");

            AssertColors(Rows("Turgur's Insects").Single(), Colors.OrangeRed, SystemColors.ControlTextColor);
        }

        [TestMethod]
        public void OnlyTheChosenColorIsReplaced()
        {
            spellsTab.SetTextColor(TabRow("Turgur's Insects"), Colors.White);
            Land("Turgur's Insects", " Tunare");

            AssertColors(Rows("Turgur's Insects").Single(), Colors.OrangeRed, Colors.White);
        }

        [TestMethod]
        // a spell, a counter, a cooldown on its own, and a spell with both a timer and a cooldown
        [DataRow("Clarity", 1)]
        [DataRow("Mana Sieve", 1)]
        [DataRow("Harvest", 1)]
        [DataRow("Defensive Discipline", 2)]
        public void EveryRowOfTheSpellIsColored(string spell, int rows)
        {
            SetColors(spell, Colors.Purple, Colors.White);
            Land(spell, "Huntor");

            Assert.HasCount(rows, Rows(spell));
            Rows(spell).ForEach(a => AssertColors(a, Colors.Purple, Colors.White));
        }

        [TestMethod]
        public void ColorsFollowTheSpell_WhenGroupedBySpell()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);
            Land("Clarity", "Joe");
            Land("Clarity", "Pigy");
            player.Player.ShowSpellsForClasses = spells.AllSpells["Clarity"].Classes.Keys.ToList();
            // two players but one spell: the window switches to grouping by spell, so names become groups
            spellWindow.UpdateSpells(100);
            Land("Clarity", "Huntor");

            var rows = Rows("Clarity");
            Assert.HasCount(3, rows);
            Assert.IsTrue(rows.All(a => a.GroupName == "Clarity"));
            rows.ForEach(a => AssertColors(a, Colors.Purple, Colors.White));
        }

        [TestMethod]
        public void LightTextGetsADarkEmptyBar()
        {
            Land("Clarity", "Huntor");
            var row = Rows("Clarity").Single();
            Assert.IsTrue(TriggerColors.IsLight(row.EmptyBarBrush.Color), "default text is dark");

            SetColors("Clarity", Colors.Purple, Colors.White);
            Assert.IsFalse(TriggerColors.IsLight(row.EmptyBarBrush.Color), "white text");

            SetColors("Clarity", Colors.Gold, Colors.DarkRed);
            Assert.IsTrue(TriggerColors.IsLight(row.EmptyBarBrush.Color), "dark red text");
        }

        [TestMethod]
        public void ColorsAreSharedByEveryCharacter()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);
            player.Player = new PlayerInfo { Name = "huntor", Level = 60, PlayerClass = PlayerClasses.Warrior, Zone = "necropolis" };
            Land("Clarity", EQSpells.SpaceYou);

            AssertColors(Rows("Clarity").Single(), Colors.Purple, Colors.White);
        }

        [TestMethod]
        public void SavedSpellsAreColoredWhenRestored()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);
            spellWindow.AddSavedYouSpells(new List<YouSpells> { new YouSpells { Name = "Clarity", TotalSecondsLeft = 60 } });

            AssertColors(Rows("Clarity").Single(), Colors.Purple, Colors.White);
        }

        [TestMethod]
        public void ChangingAndResetting_RecolorsRowsAlreadyShowing()
        {
            Land("Clarity", "Huntor");
            var row = Rows("Clarity").Single();
            var notified = new List<string>();
            row.PropertyChanged += (s, e) => notified.Add(e.PropertyName);

            SetColors("Clarity", Colors.Purple, Colors.White);
            AssertColors(row, Colors.Purple, Colors.White);
            CollectionAssert.IsSubsetOf(new[] { nameof(row.BarBrush), nameof(row.TextBrush) }, notified);

            // a second change edits the same override, which must still reach the window
            notified.Clear();
            spellsTab.SetBarColor(TabRow("Clarity"), Colors.Navy);
            AssertColors(row, Colors.Navy, Colors.White);
            CollectionAssert.Contains(notified, nameof(row.BarBrush));
            Assert.HasCount(1, settings.SpellColors);

            spellsTab.Reset(TabRow("Clarity"));
            AssertColors(row, Colors.MediumAquamarine, SystemColors.ControlTextColor);
            Assert.IsEmpty(settings.SpellColors);
            Assert.IsFalse(TabRow("Clarity").Preview.HasColorOverride);
        }

        [TestMethod]
        public void OnlyColorsThatDifferFromTheDefaultAreSaved()
        {
            var row = TabRow("Clarity");
            var defaultBar = row.Preview.BarBrush.Color;
            var defaultText = row.Preview.TextBrush.Color;
            Assert.IsEmpty(settings.SpellColors, "opening the tab saves nothing");

            SetColors("Clarity", defaultBar, defaultText);
            Assert.IsEmpty(settings.SpellColors, "picking the defaults saves nothing");
            Assert.IsFalse(row.Preview.HasColorOverride);

            SetColors("Clarity", Colors.Purple, defaultText);
            var saved = settings.SpellColors.Single();
            Assert.AreEqual("Clarity", saved.SpellName);
            Assert.AreEqual(Colors.Purple.ToString(), saved.BarColor);
            Assert.IsNull(saved.TextColor);

            spellsTab.SetBarColor(row, defaultBar);
            Assert.IsEmpty(settings.SpellColors, "picking the default again removes the spell");
            Assert.IsFalse(row.Preview.HasColorOverride);
        }

        [TestMethod]
        public void SearchAndOnlyChanged_FilterTheList()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);

            spellsTab.SearchText = " CLARITY ";
            var found = spellsTab.Spells.Cast<SpellColorViewModel>().Select(a => a.Spell.name).ToList();
            CollectionAssert.Contains(found, "Clarity");
            CollectionAssert.Contains(found, "Clarity II");
            Assert.IsTrue(found.All(a => a.Contains("Clarity", StringComparison.OrdinalIgnoreCase)));

            spellsTab.OnlyChanged = true;
            Assert.AreEqual("Clarity", spellsTab.Spells.Cast<SpellColorViewModel>().Single().Spell.name);

            spellsTab.Reset(TabRow("Clarity"));
            Assert.IsTrue(spellsTab.Spells.IsEmpty);
        }

        [TestMethod]
        public void ClassFilters_ListTheSpellsOfAnyCheckedClass()
        {
            spellsTab.Load();
            List<string> Listed() => spellsTab.Spells.Cast<SpellColorViewModel>().Select(a => a.Spell.name).ToList();
            void Check(PlayerClasses playerClass, bool isChecked) => spellsTab.Classes.Single(a => a.TheValue == playerClass).IsChecked = isChecked;
            var everything = Listed();

            Check(PlayerClasses.Cleric, true);
            CollectionAssert.Contains(Listed(), "Aegolism");
            CollectionAssert.DoesNotContain(Listed(), "Turgur's Insects");
            CollectionAssert.DoesNotContain(Listed(), "Static Strike");

            Check(PlayerClasses.Shaman, true);
            CollectionAssert.IsSubsetOf(new[] { "Aegolism", "Turgur's Insects" }, Listed());

            Check(PlayerClasses.Cleric, false);
            Check(PlayerClasses.Shaman, false);
            CollectionAssert.AreEqual(everything, Listed(), "none checked lists everything");

            Check(PlayerClasses.Other, true);
            CollectionAssert.Contains(Listed(), "Static Strike"); // from a weapon
            CollectionAssert.DoesNotContain(Listed(), "Aegolism");

            foreach (var playerClass in spellsTab.Classes)
            {
                playerClass.IsChecked = true;
            }
            CollectionAssert.AreEqual(everything, Listed(), "every spell belongs to one of the filters");
        }

        [TestMethod]
        public void TabListsExactlyTheSpellsThatGetARow_WithTheirDefaultColor()
        {
            spellsTab.Load();
            var listed = spellsTab.Spells.Cast<SpellColorViewModel>().ToDictionary(a => a.Spell.name, StringComparer.OrdinalIgnoreCase);
            Assert.IsFalse(listed.Keys.Any(string.IsNullOrWhiteSpace));
            var wrong = new List<string>();
            foreach (var spell in spells.AllSpells.Values.Where(a => !string.IsNullOrWhiteSpace(a.name)))
            {
                spellWindow.SpellList.Clear();
                spellHandler.Handle(spell, "Huntor", 0, DateTime.Now, true);
                // the timer when there is one, else the cooldown
                var row = spellWindow.SpellList.LastOrDefault();
                var expected = row != null;
                if (listed.TryGetValue(spell.name, out var tabRow) != expected)
                {
                    wrong.Add($"{spell.name}: listed {tabRow != null}, has a row {row != null}");
                }
                else if (expected && row.BarBrush.Color != tabRow.Preview.BarBrush.Color)
                {
                    wrong.Add($"{spell.name}: row {row.BarBrush.Color}, tab {tabRow.Preview.BarBrush.Color}");
                }
            }
            Assert.IsEmpty(wrong, string.Join(Environment.NewLine, wrong));
        }

        [TestMethod]
        public void BeforeTheEqFolderIsSet_TabIsEmptyAndLoadsLater()
        {
            var folder = settings.DefaultEqDirectory;
            settings.DefaultEqDirectory = string.Empty;
            spellsTab.Load();
            Assert.IsTrue(spellsTab.HasNoSpells);

            settings.DefaultEqDirectory = folder;
            spellsTab.Load();
            Assert.IsFalse(spellsTab.HasNoSpells);
        }

        [TestMethod]
        public void ColorsSurviveSavingAndOlderSettingsFilesLoad()
        {
            SetColors("Clarity", Colors.Purple, Colors.White);
            var loaded = JsonConvert.DeserializeObject<EQToolSettings>(JsonConvert.SerializeObject(settings));

            var saved = loaded.SpellColors.Single();
            Assert.AreEqual("Clarity", saved.SpellName);
            Assert.AreEqual(Colors.Purple, TriggerColors.ToBrush(saved.BarColor, null).Color);
            Assert.AreEqual(Colors.White, TriggerColors.ToBrush(saved.TextColor, null).Color);

            Assert.IsEmpty(JsonConvert.DeserializeObject<EQToolSettings>("{}").SpellColors);
            Assert.IsEmpty(JsonConvert.DeserializeObject<EQToolSettings>("{\"SpellColors\":null}").SpellColors);
        }
    }
}

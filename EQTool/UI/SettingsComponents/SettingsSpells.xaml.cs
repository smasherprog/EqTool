using EQTool.ViewModels.SettingsComponents;
using System;
using System.Windows;
using System.Windows.Controls;

namespace EQTool.UI.SettingsComponents
{
    public partial class SettingsSpells : UserControl
    {
        private readonly SettingsSpellsViewModel viewModel;

        public SettingsSpells(SettingsSpellsViewModel viewModel)
        {
            DataContext = this.viewModel = viewModel;
            InitializeComponent();
        }

        public void LoadSpells()
        {
            viewModel.Load();
        }

        // As many columns as fit, each wide enough for most spell names.
        private void TilesSizeChanged(object sender, SizeChangedEventArgs e)
        {
            Tiles.Tag = Math.Max(1, (int)(Tiles.ActualWidth / (17 * FontSize)));
        }

        private void TileClicked(object sender, RoutedEventArgs e)
        {
            OpenEditor((SpellColorViewModel)((Button)sender).DataContext);
        }

        private void BarColorClicked(object sender, RoutedEventArgs e)
        {
            var row = (SpellColorViewModel)Editor.DataContext;
            ((ColorSwatch)sender).PickColor(color => viewModel.SetBarColor(row, color));
            OpenEditor(row);
        }

        private void TextColorClicked(object sender, RoutedEventArgs e)
        {
            var row = (SpellColorViewModel)Editor.DataContext;
            ((ColorSwatch)sender).PickColor(color => viewModel.SetTextColor(row, color));
            OpenEditor(row);
        }

        private void ResetClicked(object sender, RoutedEventArgs e)
        {
            var row = (SpellColorViewModel)Editor.DataContext;
            viewModel.Reset(row);
            OpenEditor(row);
        }

        // Also called after a change: the color dialog closes the editor, and with "Only spells I changed"
        // the list is rebuilt and may not have the spell anymore.
        private void OpenEditor(SpellColorViewModel row)
        {
            Tiles.UpdateLayout();
            var tile = Tiles.ItemContainerGenerator.ContainerFromItem(row) as UIElement;
            Editor.IsOpen = false;
            Editor.DataContext = row;
            Editor.PlacementTarget = tile;
            Editor.IsOpen = tile != null;
        }
    }
}

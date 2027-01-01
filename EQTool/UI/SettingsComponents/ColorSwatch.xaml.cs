using EQTool.Models;
using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;

namespace EQTool.UI.SettingsComponents
{
    public partial class ColorSwatch : Button
    {
        // The color dialog's 16 custom colors: four free ones, then the colors that read well on the overlay.
        // Kept between picks, so a color added to them can be used in several places.
        private static int[] customColors = Enumerable.Repeat(Colors.White, 4)
            .Concat(TriggerColors.Names.Select(a => TriggerColors.ToBrush(a, Brushes.White).Color))
            .Select(a => a.R | (a.G << 8) | (a.B << 16))
            .ToArray();

        public ColorSwatch()
        {
            InitializeComponent();
        }

        // Lets the user choose a color, starting from this one. Nothing is picked when they cancel.
        public void PickColor(Action<MediaColor> picked)
        {
            var current = ((SolidColorBrush)Background).Color;
            var start = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
            using (var dialog = new System.Windows.Forms.ColorDialog { Color = start, CustomColors = customColors, FullOpen = true })
            {
                var result = dialog.ShowDialog();
                customColors = dialog.CustomColors;
                if (result == System.Windows.Forms.DialogResult.OK)
                {
                    picked(MediaColor.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B));
                }
            }
        }
    }
}

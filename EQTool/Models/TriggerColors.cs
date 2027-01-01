using System.Collections.Generic;
using System.Windows.Media;

namespace EQTool.Models
{
    // The named colors that every color picker offers next to the full range (see ColorSwatch),
    // plus a helper to turn a stored color into a brush at runtime.
    //
    // Timer bars and overlay/display text are drawn on a near-black background (the overlay
    // fills with ARGB 200,10,10,10), so the palette is deliberately curated rather than the full
    // ~140-name WPF Brushes set: every entry is bright/medium enough to read against black, and
    // the hues are spread out so no two are easy to confuse (the old list had e.g. Yellow next to
    // White and many near-duplicate pastels and near-black colors that vanished on the overlay).
    // Ordered by hue (with White first) so the picker reads as a rainbow.
    //
    // Colors are saved as "#AARRGGBB", which is what the picker gives. Older versions saved color
    // names, and the built-in triggers are written with them; ToHex turns those into the same format.
    public static class TriggerColors
    {
        public static readonly List<string> Names = new List<string>
        {
            "White",
            "Red",
            "Orange",
            "Gold",
            "GreenYellow",
            "LimeGreen",
            "SpringGreen",
            "DeepSkyBlue",
            "CornflowerBlue",
            "MediumPurple",
            "Magenta",
            "HotPink",
        };

        // Whether black has a higher WCAG contrast ratio against this color than white does.
        public static bool IsLight(System.Windows.Media.Color color)
        {
            double Channel(double v)
            {
                v /= 255.0;
                return v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            var luminance = (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
            // Contrast vs white is 1.05/(L+0.05); vs black is (L+0.05)/0.05. White wins below
            // L ≈ 0.179 (sqrt(1.05*0.05) - 0.05), black wins above it.
            return luminance > 0.179;
        }

        // The color as "#AARRGGBB", or unchanged when it isn't a color.
        public static string ToHex(string color)
        {
            return ToBrush(color, null)?.Color.ToString() ?? color;
        }

        // Resolved-brush cache so trigger fires don't allocate a BrushConverter and re-parse
        // the color name every time. Entries are frozen so they are safe to share across
        // threads; a null entry means the name failed to parse (so it isn't retried per fire).
        private static readonly Dictionary<string, SolidColorBrush> brushCache = new Dictionary<string, SolidColorBrush>(System.StringComparer.OrdinalIgnoreCase);

        public static SolidColorBrush ToBrush(string name, SolidColorBrush fallback)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return fallback;
            }
            lock (brushCache)
            {
                if (!brushCache.TryGetValue(name, out var brush))
                {
                    try
                    {
                        brush = (SolidColorBrush)new BrushConverter().ConvertFromString(name);
                        if (brush != null && brush.CanFreeze)
                        {
                            brush.Freeze();
                        }
                    }
                    catch
                    {
                        brush = null;
                    }
                    brushCache[name] = brush;
                }
                return brush ?? fallback;
            }
        }
    }
}

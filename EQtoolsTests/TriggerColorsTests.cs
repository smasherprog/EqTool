using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;

namespace EQtoolsTests
{
    [TestClass]
    public class TriggerColorsTests
    {
        // The near-black background (ARGB 200,10,10,10) the overlay paints bars/text on. Relative
        // luminance of pure black is 0, so this is effectively black for contrast purposes.
        private static double RelativeLuminance(MediaColor c)
        {
            double Channel(double v)
            {
                v /= 255.0;
                return v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        private static MediaColor ColorOf(string name) => ((SolidColorBrush)new BrushConverter().ConvertFromString(name)).Color;

        [TestMethod]
        [DataRow("Red", "#FFFF0000")]
        [DataRow("orchid", "#FFDA70D6")]
        [DataRow("#FF123456", "#FF123456")]
        [DataRow("not a color", "not a color")]
        [DataRow("", "")]
        [DataRow(null, null)]
        public void ToHexConvertsColorNames(string color, string expected)
        {
            Assert.AreEqual(expected, TriggerColors.ToHex(color));
        }

        // Older versions saved the trigger colors as names.
        [TestMethod]
        public void SavedColorNamesAreConverted()
        {
            var builtInId = BuiltInTriggers.All().First(a => !string.IsNullOrEmpty(a.BuiltInId)).BuiltInId;
            string Saved(string id, bool customized) => $@"{{ ""TriggerName"": ""mine {id}"", ""SearchText"": ""some line {id}"", ""BuiltInId"": ""{id}"", ""Customized"": {(customized ? "true" : "false")},
                ""Basic"": {{ ""DisplayTextColor"": ""Gold"" }},
                ""Timer"": {{ ""BarColor"": ""Orchid"" }},
                ""TimerEnding"": {{ ""Output"": {{ ""DisplayTextColor"": ""White"" }} }},
                ""TimerEnded"": {{ ""Output"": {{ ""DisplayTextColor"": ""#FF123456"" }} }} }}";
            var settings = JsonConvert.DeserializeObject<EQToolSettings>($@"{{ ""Triggers"": [ {Saved("", false)}, {Saved(builtInId, true)} ] }}");
            _ = EQToolSettingsLoad.SyncBuiltInTriggers(settings);
            settings = JsonConvert.DeserializeObject<EQToolSettings>(JsonConvert.SerializeObject(settings));

            var mine = settings.Triggers.Where(a => a.TriggerName.StartsWith("mine")).ToList();
            Assert.HasCount(2, mine);
            foreach (var trigger in mine)
            {
                Assert.AreEqual(Colors.Gold.ToString(), trigger.Basic.DisplayTextColor);
                Assert.AreEqual(Colors.Orchid.ToString(), trigger.Timer.BarColor);
                Assert.AreEqual(Colors.White.ToString(), trigger.TimerEnding.Output.DisplayTextColor);
                Assert.AreEqual("#FF123456", trigger.TimerEnded.Output.DisplayTextColor);
            }

            // the built-in triggers added to the list, and a new trigger's defaults
            var colors = settings.Triggers.Append(new Trigger())
                .SelectMany(a => new[] { a.Basic?.DisplayTextColor, a.Timer?.BarColor, a.TimerEnding?.Output?.DisplayTextColor, a.TimerEnded?.Output?.DisplayTextColor })
                .Concat(new[] { new TriggerOutput().DisplayTextColor, new TriggerTimer().BarColor })
                .Where(a => a != null);
            foreach (var color in colors)
            {
                StringAssert.StartsWith(color, "#");
            }
        }

        [TestMethod]
        public void EveryPaletteColorIsAValidBrush()
        {
            foreach (var name in TriggerColors.Names)
            {
                var brush = TriggerColors.ToBrush(name, null);
                Assert.IsNotNull(brush, $"{name} did not resolve to a brush.");
            }
        }

        [TestMethod]
        public void EveryPaletteColorIsReadableOnADarkBackground()
        {
            // Contrast vs black is (L + 0.05) / 0.05. Require >= 3:1 (WCAG large-text / UI), which
            // means a relative luminance of at least 0.10 — enough to keep every option visible on
            // the overlay's near-black background.
            var failures = TriggerColors.Names
                .Where(n => RelativeLuminance(ColorOf(n)) < 0.10)
                .ToList();
            Assert.IsEmpty(failures,
                "These palette colors are too dark to read on the overlay: " + string.Join(", ", failures));
        }

        [TestMethod]
        public void PaletteColorsAreNotTooCloseToEachOther()
        {
            // Regression guard against adding near-duplicate entries (two pastels, Yellow next to
            // Gold, etc.). Squared euclidean distance in RGB; the closest legitimate pair in the
            // curated palette is Gold/Orange at 50, so require at least 45 between any two colors.
            const double MinDistanceSquared = 45.0 * 45.0;
            var colors = TriggerColors.Names.Select(n => new { n, c = ColorOf(n) }).ToList();
            var tooClose = new List<string>();
            for (var i = 0; i < colors.Count; i++)
            {
                for (var j = i + 1; j < colors.Count; j++)
                {
                    var a = colors[i].c;
                    var b = colors[j].c;
                    double dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B;
                    var distSq = (dr * dr) + (dg * dg) + (db * db);
                    if (distSq < MinDistanceSquared)
                    {
                        tooClose.Add($"{colors[i].n}/{colors[j].n}");
                    }
                }
            }
            Assert.IsEmpty(tooClose, "These palette colors are too similar: " + string.Join(", ", tooClose));
        }
    }
}

using EQTool.Models;
using EQTool.Services.Map;
using EQToolShared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace EQTool.Shapes
{
    // Draws all the lines of a map as one element. Some maps have thousands of lines, and moving or
    // zooming the map is slow when each line is an element of its own.
    public class MapLines : FrameworkElement
    {
        private readonly List<MapLine> lines;
        private readonly Color[] colors;
        private readonly double[] opacities;
        private readonly double thickness;

        public MapLines(List<MapLine> lines, double thickness)
        {
            this.lines = lines;
            this.thickness = thickness;
            colors = lines.Select(a => (Color)EQMapColor.GetThemedColors(a.Color).DarkColor).ToArray();
            opacities = Enumerable.Repeat(1.0, lines.Count).ToArray();
            // the mouse is handled by the canvas behind the lines
            IsHitTestVisible = false;
        }

        // Fades each line by how far its nearest end is above or below the given height.
        public void FadeByHeight(double height, ZoneInfo zoneinfo)
        {
            var changed = false;
            for (var i = 0; i < lines.Count; i++)
            {
                var points = lines[i].Points;
                var distance = Math.Min(Math.Abs(points[0].Z - height), Math.Abs(points[1].Z - height));
                var opacity = MapOpacityHelper.GetOpacity(distance, zoneinfo);
                changed = changed || opacity != opacities[i];
                opacities[i] = opacity;
            }

            if (changed)
            {
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var pens = new Dictionary<(Color, double), Pen>();
            for (var i = 0; i < lines.Count; i++)
            {
                var key = (colors[i], opacities[i]);
                if (!pens.TryGetValue(key, out var pen))
                {
                    pen = new Pen(new SolidColorBrush(colors[i]) { Opacity = opacities[i] }, thickness);
                    pen.Freeze();
                    pens.Add(key, pen);
                }

                var points = lines[i].Points;
                drawingContext.DrawLine(pen, new Point(points[0].X, points[0].Y), new Point(points[1].X, points[1].Y));
            }
        }
    }
}

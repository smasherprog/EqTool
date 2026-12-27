using Autofac;
using EQTool.Services.Map;
using EQTool.Shapes;
using EQTool.ViewModels;
using EQToolShared;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace EQtoolsTests
{
    [TestClass]
    public class MapLinesTests : BaseTestClass
    {
        private static MapLine Line(double height1, double height2, byte red = 200)
        {
            return new MapLine
            {
                Points = new[] { new Point3D(1, 2, height1), new Point3D(3, 4, height2) },
                Color = System.Windows.Media.Color.FromRgb(red, 100, 100)
            };
        }

        // what the element really draws, in order
        private static List<GeometryDrawing> Draw(MapLines lines)
        {
            lines.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            lines.Arrange(new Rect(0, 0, 0, 0));
            return VisualTreeHelper.GetDrawing(lines).Children.Cast<GeometryDrawing>().ToList();
        }

        private static List<double> Opacities(MapLines lines)
        {
            return Draw(lines).Select(a => a.Pen.Brush.Opacity).ToList();
        }

        [STATestMethod]
        public void LinesFadeWithTheirDistanceAboveOrBelowThePlayer()
        {
            var lines = new MapLines(new List<MapLine> { Line(0, 0), Line(10, 10), Line(-20, -20), Line(100, 100), Line(100, 5) }, 2);
            CollectionAssert.AreEqual(new double[] { 1, 1, 1, 1, 1 }, Opacities(lines), "before the first location");

            var zone = new ZoneInfo { ZoneLevelHeight = 10 };
            lines.FadeByHeight(0, zone);
            CollectionAssert.AreEqual(new double[] { 1, 1, .6, .1, 1 }, Opacities(lines), "on the ground floor");

            lines.FadeByHeight(100, zone);
            CollectionAssert.AreEqual(new double[] { .1, .1, .1, 1, 1 }, Opacities(lines), "at the top");
        }

        [STATestMethod]
        public void EveryLineIsDrawnInOrder()
        {
            var lines = Draw(new MapLines(new List<MapLine> { Line(0, 0, 200), Line(0, 0, 120), Line(0, 0, 200) }, 3));

            Assert.HasCount(3, lines);
            foreach (var line in lines)
            {
                var geometry = (LineGeometry)line.Geometry;
                Assert.AreEqual(new Point(1, 2), geometry.StartPoint);
                Assert.AreEqual(new Point(3, 4), geometry.EndPoint);
                Assert.AreEqual(3, line.Pen.Thickness);
            }
            var colors = lines.Select(a => ((SolidColorBrush)a.Pen.Brush).Color).ToList();
            Assert.AreEqual(colors[0], colors[2]);
            Assert.AreNotEqual(colors[0], colors[1]);
        }

        [STATestMethod]
        public void BigMapIsOneElementThatMovesAndFadesWithThePlayer()
        {
            const string zone = "soldungb";
            var canvas = new Canvas();
            var map = container.Resolve<MapViewModel>();
            Assert.IsTrue(map.LoadMap(zone, canvas));
            var data = new MapLoad().Load(zone);
            var lines = canvas.Children.OfType<MapLines>().Single();
            Assert.HasCount(data.Lines.Count, Draw(lines));
            Assert.IsLessThan(data.Lines.Count / 10, canvas.Children.Count);

            var bottom = data.Lines.Min(a => a.Points[0].Z);
            map.UpdateLocation(new Point3D(0, 0, bottom));
            var atBottom = Opacities(lines);
            Assert.Contains(1.0, atBottom);
            Assert.Contains(.1, atBottom);
            map.UpdateLocation(new Point3D(0, 0, data.Lines.Max(a => a.Points[0].Z)));
            var atTop = Opacities(lines);
            CollectionAssert.AreNotEqual(atBottom, atTop);

            map.PanAndZoomCanvas_MouseMove(new Point(40, 25), MouseButtonState.Pressed);
            Assert.AreEqual(new Point(40, 25), lines.RenderTransform.Transform(new Point(0, 0)));
            AssertLabelsAreOnTheLines(canvas, lines, "after panning");

            map.PanAndZoomCanvas_MouseWheel(new Point(300, 200), 120);
            map.PanAndZoomCanvas_MouseWheel(new Point(100, 500), 120);
            Assert.AreEqual(1.1 * 1.1, lines.RenderTransform.Value.M11, .0001);
            AssertLabelsAreOnTheLines(canvas, lines, "after zooming in");

            map.PanAndZoomCanvas_MouseMove(new Point(75, 60), MouseButtonState.Pressed);
            AssertLabelsAreOnTheLines(canvas, lines, "after panning while zoomed in");
            CollectionAssert.AreEqual(atTop, Opacities(lines), "panning and zooming keep the fade");
        }

        private static void AssertLabelsAreOnTheLines(Canvas canvas, MapLines lines, string when)
        {
            var dots = canvas.Children.OfType<System.Windows.Shapes.Ellipse>().Where(a => a.Tag is MapLabel).ToList();
            Assert.IsNotEmpty(dots);
            foreach (var dot in dots)
            {
                var label = (MapLabel)dot.Tag;
                var expected = lines.RenderTransform.Transform(new Point(label.Point.X, label.Point.Y));
                var actual = dot.RenderTransform.Transform(new Point(Canvas.GetLeft(dot), Canvas.GetTop(dot)));
                Assert.AreEqual(expected.X, actual.X, .01, $"{label.label} {when}");
                Assert.AreEqual(expected.Y, actual.Y, .01, $"{label.label} {when}");
            }
        }
    }
}

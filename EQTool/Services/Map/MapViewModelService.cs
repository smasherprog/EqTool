using EQTool.Models;
using EQTool.Shapes;
using EQTool.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;

namespace EQTool.Services.Map
{
    public class AddPlayerToCanvasData
    {
        public string Name { get; set; }
        public double? Trackingdistance { get; set; }
        public AABB AABB { get; set; }
        public Transform Transform { get; set; }
        public Canvas Canvas { get; set; }
    }
    public class UpdateLocationData
    {
        public Point3D MapOffset { get; set; }
        public PlayerLocationCircle PlayerLocationCircle { get; set; }
        public Point3D Newlocation { get; set; }
        public Point3D Oldlocation { get; set; }
        public double? Trackingdistance { get; set; }
        public float CurrentScaling { get; set; }
        public Transform Transform { get; set; }
        public Transform EllipseTransform { get; set; }
    }
    public static class MapViewModelService
    {
        public static double ZoneLabelFontSize(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 14, 170); }
        public static double OtherLabelFontSize(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 6, 110); }
        public static double SmallFontSize(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 7, 50); }
        public static double PlayerEllipsesSize(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 10, 170); }
        public static double PlayerEllipsesThickness(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 3, 24); }
        public static double MapLinethickness(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 800, 35000, 2, 16); }
        // The stone is twice as wide as the player dot (playerlocsize / 4 in AddPlayerToCanvas), and 20:24 tall.
        public static double TombstoneHeight(AABB aabb) { return MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 40, 1750) / 2 * 24 / 20; }
        private static double GetAngleBetweenPoints(Point3D pt1, Point3D pt2)
        {
            var dx = pt2.X - pt1.X;
            var dy = pt2.Y - pt1.Y;
            var deg = Math.Atan2(dy, dx) * (180 / Math.PI);
            if (deg < 0) { deg += 360; }

            return deg;
        }

        public static void UpdateLocation(UpdateLocationData locationData)
        {
            if (locationData.PlayerLocationCircle == null)
            {
                return;
            }
            // The arrow points the way the player last moved, so keep it when they haven't moved:
            // panning, zooming and repeated locations all come through here with the same location.
            if (locationData.Newlocation.X != locationData.Oldlocation.X || locationData.Newlocation.Y != locationData.Oldlocation.Y)
            {
                var angle = GetAngleBetweenPoints(locationData.Newlocation, locationData.Oldlocation) * -1;
                locationData.PlayerLocationCircle.ArrowLine.RotateTransform = new RotateTransform(angle);
            }
            Canvas.SetLeft(locationData.PlayerLocationCircle.ArrowLine, -(locationData.Newlocation.Y + locationData.MapOffset.X) * locationData.CurrentScaling);
            Canvas.SetTop(locationData.PlayerLocationCircle.ArrowLine, -(locationData.Newlocation.X + locationData.MapOffset.Y) * locationData.CurrentScaling);

            var heighdiv2 = locationData.PlayerLocationCircle.Ellipse.Height / 2 / locationData.CurrentScaling;
            Canvas.SetLeft(locationData.PlayerLocationCircle.Ellipse, -(locationData.Newlocation.Y + locationData.MapOffset.X + heighdiv2) * locationData.CurrentScaling);
            Canvas.SetTop(locationData.PlayerLocationCircle.Ellipse, -(locationData.Newlocation.X + locationData.MapOffset.Y + heighdiv2) * locationData.CurrentScaling);

            Canvas.SetLeft(locationData.PlayerLocationCircle.PlayerName, -(locationData.Newlocation.Y + locationData.MapOffset.X) * locationData.CurrentScaling);
            Canvas.SetTop(locationData.PlayerLocationCircle.PlayerName, -(locationData.Newlocation.X + locationData.MapOffset.Y + heighdiv2) * locationData.CurrentScaling);

            if (!locationData.Trackingdistance.HasValue)
            {
                locationData.PlayerLocationCircle.TrackingEllipse.Visibility = Visibility.Hidden;
            }
            else
            {
                locationData.PlayerLocationCircle.TrackingEllipse.Visibility = Visibility.Visible;
                locationData.PlayerLocationCircle.TrackingEllipse.Height = locationData.Trackingdistance.Value;
                locationData.PlayerLocationCircle.TrackingEllipse.Width = locationData.Trackingdistance.Value;
            }

            heighdiv2 = locationData.PlayerLocationCircle.TrackingEllipse.Height / 2;
            Canvas.SetLeft(locationData.PlayerLocationCircle.TrackingEllipse, -(locationData.Newlocation.Y + locationData.MapOffset.X + heighdiv2) * locationData.CurrentScaling);
            Canvas.SetTop(locationData.PlayerLocationCircle.TrackingEllipse, -(locationData.Newlocation.X + locationData.MapOffset.Y + heighdiv2) * locationData.CurrentScaling);

            var transform = new MatrixTransform();
            var translation = new TranslateTransform(locationData.Transform.Value.OffsetX, locationData.Transform.Value.OffsetY);
            transform.Matrix = locationData.PlayerLocationCircle.ArrowLine.RotateTransform.Value * translation.Value;
            locationData.PlayerLocationCircle.ArrowLine.RenderTransform = transform;

            // Use the live shared translation so the dot follows the map when it is panned or
            // re-centered between location updates; a snapshot transform would leave it stranded.
            if (locationData.EllipseTransform != null)
            {
                locationData.PlayerLocationCircle.Ellipse.RenderTransform = locationData.EllipseTransform;
            }
            else
            {
                var transform2 = new MatrixTransform();
                var translation2 = new TranslateTransform(locationData.Transform.Value.OffsetX, locationData.Transform.Value.OffsetY);
                transform2.Matrix = translation2.Value;
                locationData.PlayerLocationCircle.Ellipse.RenderTransform = transform2;
            }

            locationData.PlayerLocationCircle.TrackingEllipse.RenderTransform = locationData.Transform;
        }

        public static PlayerLocationCircle AddPlayerToCanvas(AddPlayerToCanvasData toCanvasData)
        {
            var playerlocsize = MathHelper.ChangeRange(Math.Max(toCanvasData.AABB.MaxWidth, toCanvasData.AABB.MaxHeight), 500, 35000, 40, 1750);
            var playerstrokthickness = MathHelper.ChangeRange(Math.Max(toCanvasData.AABB.MaxWidth, toCanvasData.AABB.MaxHeight), 500, 35000, 3, 40);
            var color = System.Windows.Media.Color.FromRgb(61, 235, 52);
            byte trackingepilopacity = 5;
            if (toCanvasData.Name != "You")
            {
                var minrange = 40;
                var random = new Random(DateTime.Now.Millisecond);
                color = System.Windows.Media.Color.FromRgb(
                (byte)random.Next(minrange, 235),
                (byte)random.Next(minrange, 235),
                (byte)random.Next(minrange, 235));
                trackingepilopacity = 3;
            }

            var playerloc = new PlayerLocationCircle
            {
                PlayerName = new TextBlock
                {
                    Text = toCanvasData.Name,
                    FontSize = OtherLabelFontSize(toCanvasData.AABB),
                    Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255)),
                    RenderTransform = toCanvasData.Transform
                },
                Ellipse = new Ellipse()
                {
                    Height = playerlocsize / 4,
                    Width = playerlocsize / 4,
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = playerstrokthickness,
                    RenderTransform = new RotateTransform()
                },
                ArrowLine = new ArrowLine()
                {
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = playerstrokthickness,
                    X1 = 0,
                    Y1 = 0,
                    X2 = 0,
                    Y2 = playerlocsize,
                    ArrowLength = playerlocsize / 4,
                    ArrowEnds = ArrowEnds.End,
                    RotateTransform = new RotateTransform()
                },
                TrackingEllipse = new Ellipse()
                {
                    Height = toCanvasData.Trackingdistance ?? 100,
                    Width = toCanvasData.Trackingdistance ?? 100,
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = playerstrokthickness,
                    RenderTransform = new RotateTransform(),
                    Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(trackingepilopacity, color.R, color.G, color.B)),
                    Visibility = toCanvasData.Trackingdistance == null ? Visibility.Hidden : Visibility.Visible
                },
                Color = new SolidColorBrush(color),
                Name = toCanvasData.Name
            };
            MapViewModelService.AddToCanvas(playerloc, toCanvasData.Canvas, toCanvasData.AABB);
            return playerloc;
        }

        public static void AddToCanvas(PlayerLocationCircle playerLocationCircle, Canvas canvas, AABB aabb)
        {
            var playerlocsize = MathHelper.ChangeRange(Math.Max(aabb.MaxWidth, aabb.MaxHeight), 500, 35000, 40, 1750);
            if (playerLocationCircle.Ellipse != null)
            {
                _ = canvas.Children.Add(playerLocationCircle.Ellipse);
                Canvas.SetLeft(playerLocationCircle.Ellipse, aabb.Center.X + playerLocationCircle.Ellipse.Height + (playerLocationCircle.Ellipse.Height / 2));
                Canvas.SetTop(playerLocationCircle.Ellipse, aabb.Center.Y + playerLocationCircle.Ellipse.Height + (playerLocationCircle.Ellipse.Height / 2));
            }
            if (playerLocationCircle.PlayerName != null)
            {
                _ = canvas.Children.Add(playerLocationCircle.PlayerName);
                Canvas.SetLeft(playerLocationCircle.PlayerName, aabb.Center.X + (playerlocsize / 2));
                Canvas.SetTop(playerLocationCircle.PlayerName, aabb.Center.Y + (playerlocsize / 2));
            }
            if (playerLocationCircle.ArrowLine != null)
            {
                _ = canvas.Children.Add(playerLocationCircle.ArrowLine);
                Canvas.SetLeft(playerLocationCircle.ArrowLine, aabb.Center.X + (playerlocsize / 2));
                Canvas.SetTop(playerLocationCircle.ArrowLine, aabb.Center.Y + (playerlocsize / 2));
            }

            if (playerLocationCircle.TrackingEllipse != null)
            {
                _ = canvas.Children.Add(playerLocationCircle.TrackingEllipse);
                Canvas.SetLeft(playerLocationCircle.TrackingEllipse, aabb.Center.X + playerLocationCircle.TrackingEllipse.Height + (playerLocationCircle.TrackingEllipse.Height / 2));
                Canvas.SetTop(playerLocationCircle.TrackingEllipse, aabb.Center.Y + playerLocationCircle.TrackingEllipse.Height + (playerLocationCircle.TrackingEllipse.Height / 2));
            }
        }
    }
}

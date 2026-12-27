using EQToolShared;
using System;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;

namespace EQTool.Services.Map
{
    public static class MapOpacityHelper
    {
        private static T Clamp<T>(T val, T min, T max) where T : IComparable<T>
        {
            return val.CompareTo(min) < 0 ? min : val.CompareTo(max) > 0 ? max : val;
        }

        public static void SetOpacity(Shape l, double v)
        {
            if (l.Stroke.IsFrozen)
            {
                l.Stroke = l.Stroke.Clone();
            }

            l.Stroke.Opacity = v;
        }

        public static void SetOpacity(TextBlock l, double v)
        {
            if (l.Foreground.IsFrozen)
            {
                l.Foreground = l.Foreground.Clone();
            }

            l.Foreground.Opacity = v;
        }

        public static double GetOpacity(double shortestdistance, ZoneInfo zoneinfo)
        {
            var twiceheight = zoneinfo.ZoneLevelHeight * 2;
            if (shortestdistance < zoneinfo.ZoneLevelHeight)
            {
                return 1;
            }
            if (shortestdistance > twiceheight + zoneinfo.ZoneLevelHeight)
            {
                return .1;
            }
            var dist = ((shortestdistance - zoneinfo.ZoneLevelHeight) * -1) + twiceheight; //changed range to [0,80] with 0 being the FURTHest distance
            return Clamp((dist / twiceheight) + .1, .1, 1); // scale to [.1,1.1]
        }

        public static void AdjustOpacity(double shortestdistance, Shape shape, ZoneInfo zoneinfo)
        {
            SetOpacity(shape, GetOpacity(shortestdistance, zoneinfo));
        }

        public static void AdjustOpacity(TextBlock t, ZoneInfo zoneinfo, Point3D lastloc)
        {
            if (t.Tag is MapLabel m)
            {
                SetOpacity(t, GetOpacity(Math.Abs(m.Point.Z - lastloc.Z), zoneinfo));
            }
        }
    }
}

using System.Windows;
using System.Windows.Forms;

namespace EQTool.Services
{
    public static class WindowBounds
    {
        // The position and size to save for a window. While it is minimised or maximised its own ones
        // describe that state, so the bounds it goes back to are saved instead. Those are empty until
        // the window has been shown.
        public static Rect RectToSave(WindowState state, Rect current, Rect restoreBounds)
        {
            return state == WindowState.Normal || restoreBounds.IsEmpty ? current : restoreBounds;
        }

        public static bool isPointVisibleOnAScreen(Rect? p)
        {
            if (!p.HasValue)
            {
                return false;
            }

            return isPointVisibleOnAScreen(p.Value.TopLeft) && isPointVisibleOnAScreen(p.Value.BottomRight);
        }

        public static bool isPointVisibleOnAScreen(Point p)
        {
            foreach (var s in Screen.AllScreens)
            {
                if (p.X <= s.Bounds.Right && p.X >= s.Bounds.Left && p.Y >= s.Bounds.Top && p.Y <= s.Bounds.Bottom)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

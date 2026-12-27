using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Windows;

namespace EQtoolsTests
{
    [TestClass]
    public class WindowBoundsTests
    {
        private static readonly Rect Normal = new Rect(200, 150, 640, 450);

        [TestMethod]
        public void NormalWindowSavesItsOwnBounds()
        {
            Assert.AreEqual(Normal, WindowBounds.RectToSave(WindowState.Normal, Normal, new Rect(1, 2, 3, 4)));
        }

        [TestMethod]
        public void MinimisedOrMaximisedWindowSavesTheBoundsItGoesBackTo()
        {
            Assert.AreEqual(Normal, WindowBounds.RectToSave(WindowState.Minimized, new Rect(200, 150, 237, 39), Normal));
            Assert.AreEqual(Normal, WindowBounds.RectToSave(WindowState.Maximized, new Rect(200, 150, 2574, 1454), Normal));
        }

        [TestMethod]
        public void WindowNotShownYetSavesItsOwnBounds()
        {
            Assert.AreEqual(Normal, WindowBounds.RectToSave(WindowState.Minimized, Normal, Rect.Empty));
        }
    }
}

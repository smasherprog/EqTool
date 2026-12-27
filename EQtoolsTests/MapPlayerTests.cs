using Autofac;
using EQTool.ViewModels;
using EQToolShared.Enums;
using EQToolShared.Map;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EQtoolsTests
{
    [TestClass]
    public class MapPlayerTests : BaseTestClass
    {
        private const string Zone = "freportw";

        private MapViewModel LoadMap()
        {
            var map = container.Resolve<MapViewModel>();
            Assert.IsTrue(map.LoadMap(Zone, new Canvas()));
            return map;
        }

        private static SignalrPlayerV2 OtherPlayer(string name, double x, double y, string zone = Zone)
        {
            return new SignalrPlayerV2
            {
                Name = name,
                Server = Servers.Green,
                Zone = zone,
                X = x,
                Y = y,
                Z = 0
            };
        }

        [STATestMethod]
        public void ArrowKeepsItsDirectionUntilThePlayerMoves()
        {
            var map = LoadMap();
            map.PlayerLocationEvent(OtherPlayer("Otherguy", 100, 100));
            map.PlayerLocationEvent(OtherPlayer("Otherguy", 100, 150));
            var other = map.Players.Single();
            var direction = other.ArrowLine.RotateTransform.Angle;
            Assert.AreNotEqual(0, direction);

            map.PlayerLocationEvent(OtherPlayer("Otherguy", 100, 150));
            Assert.AreEqual(direction, other.ArrowLine.RotateTransform.Angle, "after the same location again");

            map.PanAndZoomCanvas_MouseMove(new Point(40, 25), MouseButtonState.Pressed);
            Assert.AreEqual(direction, other.ArrowLine.RotateTransform.Angle, "after panning");

            map.PanAndZoomCanvas_MouseWheel(new Point(40, 25), 120);
            Assert.AreEqual(direction, other.ArrowLine.RotateTransform.Angle, "after zooming");

            map.PlayerLocationEvent(OtherPlayer("Otherguy", 100, 100));
            Assert.AreNotEqual(direction, other.ArrowLine.RotateTransform.Angle, "after turning around");
        }

        [STATestMethod]
        public void NewPlayerAppearsWhereTheyAre()
        {
            var map = LoadMap();
            map.PlayerLocationEvent(OtherPlayer("Known", 0, 0));
            map.PlayerLocationEvent(OtherPlayer("Known", 100, 150));
            map.PlayerLocationEvent(OtherPlayer("Newcomer", 100, 150));

            var known = map.Players.Single(a => a.Name == "Known");
            var newcomer = map.Players.Single(a => a.Name == "Newcomer");
            Assert.AreEqual(Canvas.GetLeft(known.Ellipse), Canvas.GetLeft(newcomer.Ellipse));
            Assert.AreEqual(Canvas.GetTop(known.Ellipse), Canvas.GetTop(newcomer.Ellipse));
            Assert.AreEqual(Canvas.GetLeft(known.ArrowLine), Canvas.GetLeft(newcomer.ArrowLine));
            Assert.AreEqual(Canvas.GetTop(known.ArrowLine), Canvas.GetTop(newcomer.ArrowLine));
        }

        [STATestMethod]
        public void PlayersInAnotherZoneAreNotDrawn()
        {
            var map = LoadMap();
            map.PlayerLocationEvent(OtherPlayer("Oldzoneguy", 100, 150, "kael"));

            Assert.IsEmpty(map.Players);
        }
    }
}

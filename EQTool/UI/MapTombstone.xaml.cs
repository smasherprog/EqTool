using EQToolShared.HubModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EQTool.UI
{
    // A tombstone drawn on the map where a player died, and the map never lets the user drag it.
    // The stone keeps the same size on screen at every zoom level, like the player dot; the name grows
    // with zoom like the other map labels (see SetNameSize).
    public partial class MapTombstone : UserControl
    {
        private readonly TranslateTransform anchor = new TranslateTransform();
        private readonly ScaleTransform nameZoom = new ScaleTransform(1, 1);

        public SignalrTombstone Tombstone { get; }

        // mapTranslation is the map's pan offset without its zoom, so the tombstone follows the map but
        // the stone does not grow when the user zooms in.
        public MapTombstone(SignalrTombstone tombstone, double stoneHeight, Transform mapTranslation)
        {
            InitializeComponent();
            Tombstone = tombstone;
            Stone.Height = stoneHeight;
            Stone.Width = stoneHeight * 20 / 24;
            NameLabel.Text = tombstone.Name;
            NameLabel.LayoutTransform = nameZoom;

            var died = tombstone.TimeOfDeathUtc.ToLocalTime();
            var gone = tombstone.TimeOfDeathUtc.Add(SignalrTombstone.Lifetime).ToLocalTime();
            var cause = string.IsNullOrWhiteSpace(tombstone.Killer) ? " died here" : $" was slain here by {tombstone.Killer}";
            ToolTip = $"{tombstone.Name}{cause} at {died:t}.\nThis tombstone goes away at {gone:t}, or when {tombstone.Name} is resurrected.";

            var group = new TransformGroup();
            group.Children.Add(anchor);
            group.Children.Add(mapTranslation);
            RenderTransform = group;
            SizeChanged += (s, e) => PlaceAnchor();
            PlaceAnchor();
        }

        // fontSize and zoom are what the map gives its own labels at the current zoom level, so the name
        // matches them on screen.
        public void SetNameSize(double fontSize, double zoom)
        {
            NameLabel.FontSize = fontSize;
            nameZoom.ScaleX = zoom;
            nameZoom.ScaleY = zoom;
        }

        // Canvas.Left/Top give the death spot; shift the control so the foot of the stone sits on it.
        private void PlaceAnchor()
        {
            anchor.X = -ActualWidth / 2;
            anchor.Y = -Stone.Height;
        }
    }
}

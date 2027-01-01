using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace EQTool.UI
{
    public class ChainOverlayData : ChainData
    {
        public Canvas Canvas { get; set; }
        public List<FrameworkElement> ChildrenInRow { get; set; }
        public string TargetName { get; set; }
        public int ActiveAnimations { get; set; } = 0;
        public RowDefinition RowDefinition { get; set; }
        public System.Windows.Threading.DispatcherTimer RemovalTimer { get; set; }
    }

    public class OverlayMessageData
    {
        public TextBlock TextBlock { get; set; }
        public System.Windows.Threading.DispatcherTimer RemovalTimer { get; set; }
    }

    public class TimerBarData
    {
        public string Name { get; set; }
        public List<FrameworkElement> ChildrenInRow { get; set; }
        public RowDefinition RowDefinition { get; set; }
        public Storyboard Storyboard { get; set; }
        public ProgressBar ProgressBar { get; set; }
        public TextBlock RemainingText { get; set; }
        public System.Windows.Threading.DispatcherTimer TextTimer { get; set; }
    }

    public partial class EventOverlay : BaseSaveStateWindow
    {
        private readonly EQToolSettings settings;
        private readonly ActivePlayer activePlayer;
        private readonly List<ChainOverlayData> chainDatas = new List<ChainOverlayData>();
        private readonly List<TimerBarData> timerBarDatas = new List<TimerBarData>();
        private readonly List<OverlayMessageData> messageDatas = new List<OverlayMessageData>();
        private readonly IAppDispatcher appDispatcher;
        private readonly LogEvents logEvents;
        private readonly System.Windows.Threading.DispatcherTimer resizeChromeTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        // The size the single center message used to be drawn at, kept so stacked messages look the same.
        private const double MessageFontSize = 44;

        // The overlay is see-through, so snapping to or from it would line windows up against edges nobody can see.
        protected override bool CanSnap => false;

        public EventOverlay(LogEvents logEvents, EQToolSettings settings, EQToolSettingsLoad toolSettingsLoad, ActivePlayer activePlayer, IAppDispatcher appDispatcher, ConsoleViewModel consoleViewModel)
            : base(settings.OverlayWindowState, toolSettingsLoad, settings, consoleViewModel)
        {
            this.logEvents = logEvents;
            this.appDispatcher = appDispatcher;
            this.activePlayer = activePlayer;
            this.settings = settings;
            InitializeComponent();
            base.Init();
            Topmost = true;
            SaveState();
            resizeChromeTimer.Tick += (s, e) =>
            {
                if (Math.Abs((DateTime.Now - LastWindowInteraction).TotalSeconds) >= 10)
                {
                    resizeChromeTimer.Stop();
                    WindowResizeChrome.ResizeBorderThickness = new Thickness(0);
                    WindowBorder.BorderThickness = new Thickness(0, 0, 0, 0);
                }
            };
            logEvents.OverlayEvent += LogEvents_OverlayEvent;
            logEvents.CompleteHealEvent += LogParser_CHEvent;
            logEvents.TimerBarEvent += LogEvents_TimerBarEvent;
            logEvents.InOutBannerEvent += LogEvents_InOutBannerEvent;
            logEvents.CampEvent += LogEvents_CampEvent;
            logEvents.BeforePlayerChangedEvent += LogEvents_BeforePlayerChangedEvent;
        }

        private void LogEvents_OverlayEvent(object sender, OverlayEvent e)
        {
            appDispatcher.DispatchUI(() => ShowMessage(e.Text, e.ForeGround, e.Duration, e.FontSize));
        }

        private void LogEvents_InOutBannerEvent(object sender, InOutBannerEvent e)
        {
            appDispatcher.DispatchUI(() =>
            {
                InOutBanner.Visibility = string.IsNullOrEmpty(e.Text) ? Visibility.Collapsed : Visibility.Visible;
                InOutBannerText.Text = e.Text;
                InOutBannerText.Foreground = e.ForeGround;
                InOutBannerDetail.Text = e.Detail;
            });
        }

        private void ShowMessage(string text, Brush foreground, TimeSpan duration, double? fontSize = null)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            // A non-positive interval makes a DispatcherTimer fire on every idle, so the row would
            // flicker in and straight back out rather than being displayed.
            if (duration <= TimeSpan.Zero)
            {
                duration = TimeSpan.FromSeconds(5);
            }

            var message = new OverlayMessageData
            {
                TextBlock = new TextBlock
                {
                    Text = text,
                    Foreground = foreground ?? Brushes.Red,
                    // a hand-edited or corrupt settings file could carry a non-positive size, which
                    // WPF rejects, so fall back to the default rather than throwing
                    FontSize = fontSize.HasValue && fontSize.Value > 0 ? fontSize.Value : MessageFontSize,
                    FontWeight = FontWeights.Medium,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false
                },
                RemovalTimer = new System.Windows.Threading.DispatcherTimer { Interval = duration }
            };
            message.RemovalTimer.Tick += (s, e) =>
            {
                message.RemovalTimer.Stop();
                RemoveMessageRow(message);
            };

            _ = CenterTextPanel.Children.Add(message.TextBlock);
            messageDatas.Add(message);
            message.RemovalTimer.Start();
        }

        private void RemoveMessageRow(OverlayMessageData message)
        {
            if (!messageDatas.Remove(message))
            {
                return;
            }
            CenterTextPanel.Children.Remove(message.TextBlock);
        }

        private void LogParser_CHEvent(object sender, CompleteHealEvent e)
        {
            var overlay = activePlayer?.Player?.ChChainOverlay ?? false;
            var warningoverlay = activePlayer?.Player?.ChChainWarningOverlay ?? false;
            if (!overlay && !warningoverlay)
            {
                return;
            }

            appDispatcher.DispatchUI(() =>
            {
                var chaindata = GetOrCreateChain(e.Recipient);
                if (warningoverlay)
                {
                    var shouldwarn = CHService.ShouldWarnOfChain(chaindata, e);
                    if (shouldwarn)
                    {
                        ShowMessage("CH Chain Warning", Brushes.Red, TimeSpan.FromSeconds(2));
                    }
                }

                var random = new Random(DateTime.Now.Millisecond);
                var targetwidth = chaindata.Canvas.ActualWidth / 10.0;
                var target = new TextBlock
                {
                    FontSize = settings.FontSize.Value * 2,
                    Text = e.Position.ToString(),
                    Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                var textborder = new Border
                {
                    Height = 28,
                    Width = targetwidth,
                    Background = Brushes.ForestGreen,
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Child = target
                };
                var animation = new DoubleAnimation
                {
                    From = -targetwidth,
                    To = chaindata.Canvas.ActualWidth,
                    Duration = TimeSpan.FromSeconds(11)
                };

                Storyboard.SetTarget(animation, textborder);
                Storyboard.SetTargetProperty(animation, new PropertyPath(Canvas.RightProperty));

                var storyboard = new Storyboard();
                storyboard.Children.Add(animation);
                _ = chaindata.Canvas.Children.Add(textborder);

                storyboard.Completed += (s, ev) =>
                {
                    chaindata.ActiveAnimations--;
                    chaindata.Canvas.Children.Remove(textborder);
                    if (chaindata.ActiveAnimations <= 0)
                    {
                        chaindata.RemovalTimer.Stop();
                        chaindata.RemovalTimer.Start();
                    }
                };
                storyboard.Begin();
            });
        }

        private void RemoveChainRow(ChainOverlayData chaindata)
        {
            if (!chainDatas.Remove(chaindata))
            {
                return;
            }
            var rowremoved = Grid.GetRow(chaindata.ChildrenInRow.FirstOrDefault());
            Debug.WriteLine($"Removing Row {rowremoved}");
            foreach (var item in chaindata.ChildrenInRow)
            {
                ChainStackPanel.Children.Remove(item);
            }
            _ = ChainStackPanel.RowDefinitions.Remove(chaindata.RowDefinition);
            foreach (var item in chainDatas)
            {
                foreach (var cell in item.ChildrenInRow)
                {
                    var itemrow = Grid.GetRow(cell);
                    if (itemrow > rowremoved)
                    {
                        Debug.WriteLine($"Updating Row {itemrow} to {itemrow - 1}");
                        Grid.SetRow(cell, itemrow - 1);
                    }
                }
            }
            foreach (var item in timerBarDatas)
            {
                foreach (var cell in item.ChildrenInRow)
                {
                    var itemrow = Grid.GetRow(cell);
                    if (itemrow > rowremoved)
                    {
                        Grid.SetRow(cell, itemrow - 1);
                    }
                }
            }
        }

        // Picks black or white for the countdown text drawn over a timer bar, whichever reads better
        // on the bar's fill color (white text vanishes on bright bars like White/Gold; black text
        // vanishes on dark ones).
        private static SolidColorBrush ContrastingTextBrush(Brush barBrush)
        {
            var color = (barBrush as SolidColorBrush)?.Color ?? Colors.SteelBlue;
            return TriggerColors.IsLight(color) ? Brushes.Black : Brushes.White;
        }

        private void RemoveTimerBarRow(TimerBarData timerdata)
        {
            // Removing the same row twice runs the row-shifting loops below a second time and
            // pulls every row underneath it up one too many. RemoveChainRow and RemoveMessageRow
            // both guard this way already.
            if (!timerBarDatas.Remove(timerdata))
            {
                return;
            }
            var rowremoved = Grid.GetRow(timerdata.ChildrenInRow.FirstOrDefault());
            foreach (var item in timerdata.ChildrenInRow)
            {
                ChainStackPanel.Children.Remove(item);
            }
            _ = ChainStackPanel.RowDefinitions.Remove(timerdata.RowDefinition);
            foreach (var item in chainDatas)
            {
                foreach (var cell in item.ChildrenInRow)
                {
                    var itemrow = Grid.GetRow(cell);
                    if (itemrow > rowremoved)
                    {
                        Grid.SetRow(cell, itemrow - 1);
                    }
                }
            }
            foreach (var item in timerBarDatas)
            {
                foreach (var cell in item.ChildrenInRow)
                {
                    var itemrow = Grid.GetRow(cell);
                    if (itemrow > rowremoved)
                    {
                        Grid.SetRow(cell, itemrow - 1);
                    }
                }
            }
        }

        private void StopTimerBar(TimerBarData timerdata)
        {
            timerdata.Storyboard.Stop();
            timerdata.TextTimer?.Stop();
            RemoveTimerBarRow(timerdata);
        }

        private void LogEvents_CampEvent(object sender, CampEvent e)
        {
            RemoveDisciplineBars();
        }

        private void LogEvents_BeforePlayerChangedEvent(object sender, BeforePlayerChangedEvent e)
        {
            RemoveDisciplineBars();
        }

        // your disciplines don't carry over to another character
        private void RemoveDisciplineBars()
        {
            appDispatcher.DispatchUI(() =>
            {
                foreach (var bar in timerBarDatas.Where(a => P99Disciplines.IsDiscipline(a.Name)).ToList())
                {
                    StopTimerBar(bar);
                }
            });
        }

        private void LogEvents_TimerBarEvent(object sender, Models.TimerBarEvent e)
        {
            appDispatcher.DispatchUI(() =>
            {
                var existing = timerBarDatas.FirstOrDefault(t => t.Name == e.Name);
                if (existing != null)
                {
                    StopTimerBar(existing);
                }

                var timerdata = new TimerBarData
                {
                    Name = e.Name,
                    ChildrenInRow = new List<FrameworkElement>(),
                    RowDefinition = new RowDefinition { MaxHeight = settings.FontSize.Value * 2.2 }
                };

                var nameLabel = new TextBlock
                {
                    Height = settings.FontSize.Value * 2,
                    FontSize = settings.FontSize.Value * 1.5,
                    Text = e.Name,
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 4, 0)
                };
                var nameBorder = new Border
                {
                    CornerRadius = new CornerRadius(3),
                    Background = Brushes.Chocolate,
                    BorderThickness = new Thickness(2),
                    BorderBrush = Brushes.Black,
                    Child = nameLabel
                };

                var barBrush = e.BarColor ?? Brushes.SteelBlue;
                var progressBar = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 100,
                    Height = settings.FontSize.Value * 2,
                    Foreground = barBrush,
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 10, 10, 10)),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Brushes.White,
                    IsHitTestVisible = false
                };
                timerdata.ProgressBar = progressBar;

                // Countdown text color is chosen to contrast the bar's fill color, with a thin glow
                // of the opposite shade so it also stays readable over the near-black drained
                // portion of the bar (the text sits over both regions as the bar empties).
                var textBrush = ContrastingTextBrush(barBrush);
                var remainingText = new TextBlock
                {
                    Text = e.TotalSeconds.ToString(),
                    Foreground = textBrush,
                    FontSize = settings.FontSize.Value * 2,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0),
                    IsHitTestVisible = false,
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        Color = textBrush == Brushes.Black ? Colors.White : Colors.Black,
                        ShadowDepth = 0,
                        BlurRadius = 3,
                        Opacity = 0.9
                    }
                };
                timerdata.RemainingText = remainingText;

                var barGrid = new Grid();
                _ = barGrid.Children.Add(progressBar);
                _ = barGrid.Children.Add(remainingText);

                var getrow = ChainStackPanel.RowDefinitions.Count;
                Grid.SetRow(nameBorder, getrow);
                Grid.SetColumn(nameBorder, 0);
                Grid.SetRow(barGrid, getrow);
                Grid.SetColumn(barGrid, 1);

                ChainStackPanel.RowDefinitions.Add(timerdata.RowDefinition);
                _ = ChainStackPanel.Children.Add(nameBorder);
                _ = ChainStackPanel.Children.Add(barGrid);
                timerdata.ChildrenInRow.Add(nameBorder);
                timerdata.ChildrenInRow.Add(barGrid);
                timerBarDatas.Add(timerdata);

                var animation = new DoubleAnimation
                {
                    From = 100,
                    To = 0,
                    Duration = TimeSpan.FromSeconds(e.TotalSeconds)
                };
                Storyboard.SetTarget(animation, progressBar);
                Storyboard.SetTargetProperty(animation, new PropertyPath(ProgressBar.ValueProperty));

                var storyboard = new Storyboard();
                storyboard.Children.Add(animation);
                timerdata.Storyboard = storyboard;

                var startTime = DateTime.UtcNow;
                var totalSeconds = e.TotalSeconds;
                var textTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(200)
                };
                timerdata.TextTimer = textTimer;
                textTimer.Tick += (s, ev) =>
                {
                    var remaining = totalSeconds - (DateTime.UtcNow - startTime).TotalSeconds;
                    remainingText.Text = remaining > 0 ? Math.Ceiling(remaining).ToString() : "0";
                };
                textTimer.Start();

                storyboard.Completed += (s, ev) =>
                {
                    appDispatcher.DispatchUI(() =>
                    {
                        timerdata.TextTimer?.Stop();
                        RemoveTimerBarRow(timerdata);
                    });
                };

                storyboard.Begin();
            });
        }

        private ChainOverlayData GetOrCreateChain(string targetname)
        {
            var chaindata = chainDatas.FirstOrDefault(a => a.TargetName == targetname);
            if (chaindata != null)
            {
                chaindata.ActiveAnimations += 1;
                return chaindata;
            }
            chaindata = new ChainOverlayData
            {
                Canvas = new Canvas(),
                ChildrenInRow = new List<FrameworkElement>(),
                TargetName = targetname,
                ActiveAnimations = 1,
                RowDefinition = new RowDefinition { MaxHeight = 30 },
                RemovalTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }
            };
            chaindata.RemovalTimer.Tick += (s, e) =>
            {
                chaindata.RemovalTimer.Stop();
                if (chaindata.ActiveAnimations <= 0)
                {
                    RemoveChainRow(chaindata);
                }
            };

            chaindata.Canvas.IsHitTestVisible = false;
            chaindata.Canvas.Background = Brushes.Transparent;
            var target = new TextBlock
            {
                Height = 30,
                FontSize = settings.FontSize.Value * 1.5,
                Text = targetname,
                Padding = new Thickness(4),
                Foreground = Brushes.Black,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var textborder = new Border
            {
                CornerRadius = new CornerRadius(3),
                Background = Brushes.Chocolate,
                BorderThickness = new Thickness(2),
                BorderBrush = Brushes.Black,
                Child = target
            };
            var getrow = ChainStackPanel.RowDefinitions.Count;
            Debug.WriteLine($"Adding row {getrow}");
            Grid.SetRow(textborder, getrow);
            Grid.SetZIndex(textborder, 1);
            Grid.SetColumn(textborder, 0);
            Grid.SetRow(chaindata.Canvas, getrow);
            Grid.SetColumn(chaindata.Canvas, 1);
            Grid.SetZIndex(chaindata.Canvas, 0);
            var stackpanel = new StackPanel { Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 10, 10, 10)), Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Stretch, Height = 30 };
            Grid.SetRow(stackpanel, getrow);
            Grid.SetColumn(stackpanel, 1);
            ChainStackPanel.RowDefinitions.Add(chaindata.RowDefinition);
            _ = ChainStackPanel.Children.Add(textborder);
            _ = ChainStackPanel.Children.Add(stackpanel);
            _ = ChainStackPanel.Children.Add(chaindata.Canvas);
            chaindata.ChildrenInRow.Add(textborder);
            chaindata.ChildrenInRow.Add(stackpanel);
            chaindata.ChildrenInRow.Add(chaindata.Canvas);
            chainDatas.Add(chaindata);
            chaindata.Canvas.UpdateLayout();
            for (var i = 0; i < 10; i++)
            {
                _ = stackpanel.Children.Add(new Border
                {
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Height = 30,
                    Width = chaindata.Canvas.ActualWidth / 10,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    BorderBrush = Brushes.WhiteSmoke,
                    BorderThickness = new Thickness(1, 0, 1, 2),
                    Child = new TextBlock
                    {
                        Text = (i + 1).ToString(),
                        Foreground = Brushes.Red,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                        Width = chaindata.Canvas.ActualWidth / 10,
                        HorizontalAlignment = HorizontalAlignment.Stretch
                    }
                });

            }
            return chaindata;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (logEvents != null)
            {
                logEvents.OverlayEvent -= LogEvents_OverlayEvent;
                logEvents.CompleteHealEvent -= LogParser_CHEvent;
                logEvents.TimerBarEvent -= LogEvents_TimerBarEvent;
                logEvents.InOutBannerEvent -= LogEvents_InOutBannerEvent;
                logEvents.CampEvent -= LogEvents_CampEvent;
                logEvents.BeforePlayerChangedEvent -= LogEvents_BeforePlayerChangedEvent;
            }
            resizeChromeTimer.Stop();
            foreach (var chaindata in chainDatas)
            {
                chaindata.RemovalTimer?.Stop();
            }
            foreach (var message in messageDatas)
            {
                message.RemovalTimer?.Stop();
            }

            base.OnClosing(e);
        }

        private void Grid_MouseEnter(object sender, MouseEventArgs e)
        {
            WindowResizeChrome.ResizeBorderThickness = new Thickness(8);
            WindowBorder.BorderThickness = new Thickness(1, 1, 1, 1);
            LastWindowInteraction = DateTime.Now;
        }

        private void Grid_MouseLeave(object sender, MouseEventArgs e)
        {
            resizeChromeTimer.Stop();
            resizeChromeTimer.Start();
        }
    }
}

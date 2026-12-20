using EQTool.Models;
using EQTool.Services;
using EQTool.Services.Handlers;
using EQTool.ViewModels;
using EQToolShared;
using EQToolShared.Enums;
using EQToolShared.HubModels;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EQTool.UI
{
    public partial class MappingWindow : BaseSaveStateWindow
    {
        private readonly LogEvents logEvents;
        private readonly MapViewModel mapViewModel;
        private readonly ActivePlayer activePlayer;
        private readonly PlayerTrackerService playerTrackerService;
        private readonly IAppDispatcher appDispatcher;
        private readonly TombstoneHandler tombstoneHandler;
        private readonly System.Timers.Timer UITimer;

        public MappingWindow(
            MapViewModel mapViewModel,
            ActivePlayer activePlayer,
            LogEvents logEvents,
            EQToolSettings settings,
            PlayerTrackerService playerTrackerService,
            EQToolSettingsLoad toolSettingsLoad,
            TombstoneHandler tombstoneHandler,
            IAppDispatcher appDispatcher, ConsoleViewModel consoleViewModel,
            LoggingService loggingService) : base(settings.MapWindowState, toolSettingsLoad, settings, consoleViewModel)
        {
            loggingService.Log(string.Empty, EventType.OpenMap, activePlayer?.Player?.Server);
            this.activePlayer = activePlayer;
            this.logEvents = logEvents;
            this.playerTrackerService = playerTrackerService;
            this.appDispatcher = appDispatcher;
            this.tombstoneHandler = tombstoneHandler;
            DataContext = this.mapViewModel = mapViewModel;
            InitializeComponent();
            base.Init();
            _ = mapViewModel.LoadDefaultMap(Map);
            Map.ZoneName = mapViewModel.ZoneName;
            Map.Height = Math.Abs(mapViewModel.AABB.MaxHeight);
            Map.Width = Math.Abs(mapViewModel.AABB.MaxWidth);
            this.logEvents.PlayerLocationEvent += LogParser_PlayerLocationEvent;
            this.logEvents.YouZonedEvent += LogParser_PlayerZonedEvent;
            this.logEvents.WelcomeEvent += LogEvents_WelcomeEvent;
            this.logEvents.SlainEvent += LogParser_DeathEvent;
            this.logEvents.AfterPlayerChangedEvent += LogEvents_PayerChangedEvent;
            this.logEvents.OtherPlayerLocationReceivedRemoteEvent += LogEvents_OtherPlayerLocationReceivedRemoteEvent;
            this.logEvents.PlayerDisconnectReceivedRemoteEvent += LogEvents_PlayerDisconnectReceivedRemoteEvent;
            this.tombstoneHandler.TombstoneAdded += TombstoneHandler_TombstoneAdded;
            this.tombstoneHandler.TombstoneRemoved += TombstoneHandler_TombstoneRemoved;
            KeyDown += PanAndZoomCanvas_KeyDown;
            Map.CancelTimerEvent += Map_CancelTimerEvent;
            Map.TimerMenu_ClosedEvent += Map_TimerMenu_ClosedEvent;
            Map.TimerMenu_OpenedEvent += Map_TimerMenu_OpenedEvent;
            UITimer = new System.Timers.Timer(1000);
            UITimer.Elapsed += UITimer_Elapsed;
            UITimer.Enabled = true;
        }
        private void LogEvents_PlayerDisconnectReceivedRemoteEvent(object sender, PlayerDisconnectReceivedRemoteEvent e)
        {
            mapViewModel.PlayerDisconnected(e.Player);
        }

        // Tombstones from other players arrive on SignalR threads.
        private void TombstoneHandler_TombstoneAdded(object sender, SignalrTombstone e)
        {
            appDispatcher.DispatchUI(() => mapViewModel.AddTombstone(e));
        }

        private void TombstoneHandler_TombstoneRemoved(object sender, SignalrTombstone e)
        {
            appDispatcher.DispatchUI(() => mapViewModel.RemoveTombstone(e.Id));
        }

        private void LogEvents_OtherPlayerLocationReceivedRemoteEvent(object sender, OtherPlayerLocationReceivedRemoteEvent e)
        {
            mapViewModel.PlayerLocationEvent(e.Player);
        }

        private void LogEvents_PayerChangedEvent(object sender, AfterPlayerChangedEvent e)
        {
            if (mapViewModel.LoadDefaultMap(Map))
            {
                Map.ZoneName = mapViewModel.ZoneName;
                Map.Height = Math.Abs(mapViewModel.AABB.MaxHeight);
                Map.Width = Math.Abs(mapViewModel.AABB.MaxWidth);
            }
        }

        private void Map_PanAndZoomCanvas_MouseDownEvent(object sender, MouseButtonEventArgs e)
        {
            var mousePostion = e.GetPosition(Map);
            mapViewModel.PanAndZoomCanvas_MouseDown(mousePostion, e);
        }

        private void Map_TimerMenu_OpenedEvent(object sender, RoutedEventArgs e)
        {
            mapViewModel.TimerMenu_Opened();
        }

        private void Map_TimerMenu_ClosedEvent(object sender, RoutedEventArgs e)
        {
            mapViewModel.TimerMenu_Closed();
        }

        private void Map_CancelTimerEvent(object sender, EventArgs e)
        {
            _ = mapViewModel.DeleteSelectedTimer();
        }

        private void LogParser_DeathEvent(object sender, SlainEvent e)
        {
            if (playerTrackerService.IsPlayer(e.Victim))
            {
                return;
            }

            if (activePlayer.Player?.MapKillTimers == true)
            {
                var zonetimer = ZoneSpawnTimes.GetSpawnTime(e.Victim, mapViewModel.ZoneName);
                var mw = mapViewModel.AddTimer(zonetimer, e.Victim, true);
                mapViewModel.MoveToPlayerLocation(mw);
            }
        }

        private void UITimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            appDispatcher.DispatchUI(() => mapViewModel.UpdateTimerWidgest());
        }

        private void PanAndZoomCanvas_KeyDown(object sender, KeyEventArgs e)
        {
            var scale = MathHelper.ChangeRange(Math.Max(mapViewModel.AABB.MaxWidth, mapViewModel.AABB.MaxHeight), 500, 35000, 60, 300);
            switch (e.Key)
            {
                case Key.Left:
                case Key.A:
                    mapViewModel.MoveMap(scale, 0);
                    break;
                case Key.Right:
                case Key.D:
                    mapViewModel.MoveMap(-scale, 0);
                    break;
                case Key.Up:
                case Key.W:
                    mapViewModel.MoveMap(0, scale);
                    break;
                case Key.Down:
                case Key.S:
                    mapViewModel.MoveMap(0, -scale);
                    break;
                default:
                    return;

            }
        }


        private void LogEvents_WelcomeEvent(object sender, WelcomeEvent e)
        {
            if (mapViewModel.LoadDefaultMap(Map))
            {
                Map.ZoneName = mapViewModel.ZoneName;
                Map.Height = Math.Abs(mapViewModel.AABB.MaxHeight);
                Map.Width = Math.Abs(mapViewModel.AABB.MaxWidth);
            }
        }

        private void LogParser_PlayerZonedEvent(object sender, YouZonedEvent e)
        {
            if (mapViewModel.LoadMap(e.ShortName, Map))
            {
                Map.ZoneName = mapViewModel.ZoneName;
                Map.Height = Math.Abs(mapViewModel.AABB.MaxHeight);
                Map.Width = Math.Abs(mapViewModel.AABB.MaxWidth);
            }
        }

        private void LogParser_PlayerLocationEvent(object sender, PlayerLocationEvent e)
        {
            mapViewModel.UpdateLocation(e.Location);
        }

        protected override void ApplyFadeEffect()
        {
            _savedWindowBackground = Background;
            Background = new SolidColorBrush(Colors.Black) { Opacity = 0.75 };
            if (FindName("WindowOuterBorder") is Border outerBorder)
            {
                _savedBorderThickness = outerBorder.BorderThickness;
                outerBorder.BorderThickness = new Thickness(0);
            }
            if (FindName("TitleBarBorder") is Border titleBar)
            {
                titleBar.Opacity = 0.0;
            }
        }

        protected override void RemoveFadeEffect()
        {
            Background = _savedWindowBackground;
            if (FindName("WindowOuterBorder") is Border outerBorder)
            {
                outerBorder.BorderThickness = _savedBorderThickness;
            }
            if (FindName("TitleBarBorder") is Border titleBar)
            {
                titleBar.Opacity = 1.0;
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            UITimer?.Stop();
            UITimer?.Dispose();
            if (logEvents != null)
            {
                logEvents.PlayerLocationEvent -= LogParser_PlayerLocationEvent;
                logEvents.YouZonedEvent -= LogParser_PlayerZonedEvent;
                logEvents.WelcomeEvent -= LogEvents_WelcomeEvent;
                logEvents.SlainEvent -= LogParser_DeathEvent;
                logEvents.AfterPlayerChangedEvent -= LogEvents_PayerChangedEvent;
                logEvents.OtherPlayerLocationReceivedRemoteEvent -= LogEvents_OtherPlayerLocationReceivedRemoteEvent;
                logEvents.PlayerDisconnectReceivedRemoteEvent -= LogEvents_PlayerDisconnectReceivedRemoteEvent;
            }
            if (tombstoneHandler != null)
            {
                tombstoneHandler.TombstoneAdded -= TombstoneHandler_TombstoneAdded;
                tombstoneHandler.TombstoneRemoved -= TombstoneHandler_TombstoneRemoved;
            }

            KeyDown -= PanAndZoomCanvas_KeyDown;
            if (Map != null)
            {
                Map.CancelTimerEvent -= Map_CancelTimerEvent;
                Map.TimerMenu_ClosedEvent -= Map_TimerMenu_ClosedEvent;
                Map.TimerMenu_OpenedEvent -= Map_TimerMenu_OpenedEvent;
            }
            base.OnClosing(e);
        }

        private void PanAndZoomCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            mapViewModel.PanAndZoomCanvas_MouseUp(e.GetPosition(Map));
        }

        private void PanAndZoomCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            mapViewModel.PanAndZoomCanvas_MouseMove(e.GetPosition(Map), e.LeftButton);
        }

        private void PanAndZoomCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            mapViewModel.PanAndZoomCanvas_MouseWheel(e.GetPosition(Map), e.Delta);
            mapViewModel.CenterMapOnPlayer();
        }
    }
}

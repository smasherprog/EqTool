using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared;
using EQToolShared.HubModels;
using EQToolShared.Map;
using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Media;

namespace EQTool.Models
{
    public class SignalrPlayerHub
    {
        private readonly HubConnection connection;
        private readonly ActivePlayer activePlayer;
        private readonly LogParser logParser;
        private readonly LogEvents logEvents;
        private readonly System.Timers.Timer timer;
        private SignalrPlayerV2 LastPlayer;
        private readonly EQSpells spells;
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

        public SignalrPlayerHub(EQSpells spells, LogEvents logEvents, LogParser logParser, ActivePlayer activePlayer, SpellWindowViewModel spellWindowViewModel)
        {
            this.spells = spells;
            this.logEvents = logEvents;
            this.activePlayer = activePlayer;
            this.logParser = logParser;
            this.spellWindowViewModel = spellWindowViewModel;
            var url = "https://www.pigparse.org/PP";
            connection = new HubConnectionBuilder()
              .WithUrl(url)
              .WithAutomaticReconnect()
              .Build();
            _ = connection.On("PlayerLocationEvent", (SignalrPlayerV2 p) =>
            {
                if (!(p.Server == activePlayer?.Player?.Server && p.Name == activePlayer?.Player?.Name))
                {
                    this.logEvents.Handle(new OtherPlayerLocationReceivedRemoteEvent { Player = p });
                }
            });
            _ = connection.On("PlayerDisconnected", (SignalrPlayerV2 p) =>
            {
                if (!(p.Server == activePlayer?.Player?.Server && p.Name == activePlayer?.Player?.Name))
                {
                    this.logEvents.Handle(new PlayerDisconnectReceivedRemoteEvent { Player = p });
                }
            });
            _ = connection.On("AddCustomTrigger", (SignalrCustomTimer p) =>
            {
                CustomTriggerReceived(p);
            });
            _ = connection.On("TombstoneAddedEvent", (SignalrTombstone p) =>
            {
                TombstoneReceivedRemotely(p, false);
            });
            _ = connection.On("TombstoneRemovedEvent", (SignalrTombstone p) =>
            {
                TombstoneReceivedRemotely(p, true);
            });
            connection.Closed += async (error) =>
            {
                await Task.Delay(new Random().Next(0, 5) * 1000);
                await SignalrConnectWithRetry();
            };
            try
            {
                _ = Task.Factory.StartNew(async () =>
                {
                    await SignalrConnectWithRetry();
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());
            }

            connection.Reconnected += connectionId =>
            {
                JoinServerGroup();
                return Task.CompletedTask;
            };
            this.logEvents.AfterPlayerChangedEvent += (s, e) => JoinServerGroup();
            this.logEvents.PlayerLocationEvent += SendMyLocationToOthers;
            this.logEvents.CampEvent += LogParser_CampEvent;
            this.logEvents.YouZonedEvent += LogEvents_YouZonedEvent;
            this.logEvents.TombstoneShareEvent += SendTombstoneToOthers;
            timer = new System.Timers.Timer();
            timer.Elapsed += Timer_Elapsed;
            timer.Interval = 1000 * 10;
            timer.Start();
        }


        private void InvokeAsync<T>(string name, T obj)
        {
            if (connection.State == HubConnectionState.Connected && obj != null)
            {
                _ = connection.InvokeAsync(name, obj);
            }
        }

        private void LogParser_CampEvent(object sender, CampEvent e)
        {
            if (!e.IsTest)
            {
                LastPlayer = null;
            }
        }

        private void LogEvents_YouZonedEvent(object sender, YouZonedEvent e)
        {
            if (e.IsTest)
            {
                return;
            }

            // The last location is from before zoning, so stop resending it until the next /loc.
            // /who also raises this event without the player moving, so only forget the location
            // when the player really entered a zone or the zone is a different one.
            if (e.Line?.StartsWith("You have entered ") == true || Zones.TranslateToMapName(e.ShortName) != Zones.TranslateToMapName(LastPlayer?.Zone))
            {
                LastPlayer = null;
            }
        }

        private void Timer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (LastPlayer != null && activePlayer?.Player?.Server != null)
            {
                if ((DateTime.Now - logParser.LastYouActivity).TotalMinutes > 5)
                {
                    LastPlayer = null;
                }
                else
                {
                    InvokeAsync("PlayerLocationEvent", LastPlayer);
                }
            }
        }

        private async Task SignalrConnectWithRetry()
        {
            while (!cancellationTokenSource.IsCancellationRequested)
            {
                try
                {
                    await connection.StartAsync();
                    try
                    {
                        JoinServerGroup();
                    }
                    catch { }
                    return;
                }
                catch (Exception)
                {
                    await Task.Delay(5000);
                }
            }
        }

        private void JoinServerGroup()
        {
            InvokeAsync("JoinServerGroup", activePlayer?.Player?.Server);
        }

        private void SendMyLocationToOthers(object sender, PlayerLocationEvent e)
        {
            if (activePlayer?.Player?.Server != null && !e.IsTest)
            {
                LastPlayer = new SignalrPlayerV2
                {
                    Zone = activePlayer.Player.Zone,
                    GuildName = activePlayer.Player.GuildName,
                    Server = activePlayer.Player.Server.Value,
                    Sharing = activePlayer.Player.MapLocationSharing,
                    Name = activePlayer.Player.Name,
                    TrackingDistance = activePlayer.Player.TrackingDistance,
                    X = e.Location.X,
                    Y = e.Location.Y,
                    Z = e.Location.Z
                };
                InvokeAsync("PlayerLocationEvent", LastPlayer);
            }
        }

        private void SendTombstoneToOthers(object sender, TombstoneShareEvent e)
        {
            if (e.Tombstone == null || activePlayer?.Player?.Server == null)
            {
                return;
            }
            var t = e.Tombstone;
            InvokeAsync(e.Removed ? "TombstoneRemovedEvent" : "TombstoneAddedEvent", t);
        }

        private void TombstoneReceivedRemotely(SignalrTombstone p, bool removed)
        {
            if (p == null || activePlayer?.Player == null || p.Server != activePlayer.Player.Server)
            {
                return;
            }
            logEvents.Handle(new TombstoneReceivedRemoteEvent { Tombstone = p, Removed = removed });
        }

        public void CustomTriggerReceived(SignalrCustomTimer p)
        {
            if (p.Server == activePlayer?.Player?.Server)
            {
                spellWindowViewModel.TryAdd(Create(p));
            }
        }

        private TimerViewModel Create(HubCustomTimer e)
        {
            if (e.SpellNameIcon == null || !spells.AllSpells.TryGetValue(e.SpellNameIcon, out var spellicon))
            {
                _ = spells.AllSpells.TryGetValue("Feign Death", out spellicon);
            }
            var color = Brushes.DarkSeaGreen;
            if (e.Name == "Kael Faction Pull In Progress")// should change these to be enums
            {
                color = Brushes.LightPink;
            }
            return new TimerViewModel
            {
                PercentLeft = 100,
                GroupName = CustomTimer.CustomerTime,
                ProgressBarColor = color,
                Name = e.Name,
                Rect = spellicon.Rect,
                Icon = spellicon.SpellIcon,
                TotalDuration = TimeSpan.FromSeconds(e.DurationInSeconds),
                TotalRemainingDuration = TimeSpan.FromSeconds(e.DurationInSeconds),
                UpdatedDateTime = DateTime.Now
            };
        }

        public void Dispose()
        {
            cancellationTokenSource.Cancel();
        }
    }
}

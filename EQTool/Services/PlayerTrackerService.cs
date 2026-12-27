using EQTool.Models;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace EQTool.Services
{
    public class PlayerTrackerService
    {
        private readonly LogEvents logEvents;
        private readonly PigParseApi pigParseApi;
        private readonly ActivePlayer activePlayer;
        private readonly LoggingService loggingService;
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly IAppDispatcher appDispatcher;

        private readonly Dictionary<string, EQToolShared.APIModels.PlayerControllerModels.Player> AllPlayers = new Dictionary<string, EQToolShared.APIModels.PlayerControllerModels.Player>(StringComparer.InvariantCultureIgnoreCase);
        private readonly Dictionary<string, EQToolShared.APIModels.PlayerControllerModels.Player> DirtyPlayers = new Dictionary<string, EQToolShared.APIModels.PlayerControllerModels.Player>(StringComparer.InvariantCultureIgnoreCase);
        private readonly System.Timers.Timer UITimer;
        private readonly object ContainerLock = new object();

        // Uploads run one after the other, so one that has to be sent again can't undo a newer one.
        internal Task uploads = Task.CompletedTask;
        internal const int MaxUploadAttempts = 10;
        internal TimeSpan UploadRetryDelay = TimeSpan.FromSeconds(20);

        public PlayerTrackerService(IAppDispatcher appDispatcher, LogEvents logEvents, ActivePlayer activePlayer, PigParseApi pigParseApi, LoggingService loggingService, SpellWindowViewModel spellWindowViewModel)
        {
            this.logEvents = logEvents;
            this.logEvents.WhoPlayerEvent += LogParser_WhoPlayerEvent;
            UITimer = new System.Timers.Timer(20000);// every 20 seconds
            UITimer.Elapsed += UITimer_Elapsed;
            UITimer.Enabled = true;
            this.pigParseApi = pigParseApi;
            this.activePlayer = activePlayer;
            this.loggingService = loggingService;
            this.spellWindowViewModel = spellWindowViewModel;
            this.appDispatcher = appDispatcher;
        }

        public bool IsPlayer(string name)
        {
            if (name == EQSpells.You || name == EQSpells.SpaceYou)
            {
                return true;
            }

            lock (ContainerLock)
            {
                return AllPlayers.ContainsKey(name);
            }
        }

        public EQToolShared.APIModels.PlayerControllerModels.Player GetPlayer(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith(" "))
            {
                return null;
            }
            lock (ContainerLock)
            {
                if (AllPlayers.TryGetValue(name, out var p))
                {
                    return p;
                }
                return null;
            }
        }

        internal void UITimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (activePlayer.Player?.Server == null)
            {
                return;
            }

            var playerswithoutclasses = new List<EQToolShared.APIModels.PlayerControllerModels.Player>();

            lock (ContainerLock)
            {
                if (DirtyPlayers.Any())
                {
                    uploads = UploadAfter(uploads, DirtyPlayers.Values.ToList(), activePlayer.Player.Server.Value);
                    DirtyPlayers.Clear();
                }
                playerswithoutclasses = AllPlayers.Values.Where(a => !a.PlayerClass.HasValue).ToList();
            }
            try
            {
                var players = pigParseApi.GetPlayerData(playerswithoutclasses.Select(a => a.Name).Distinct().ToList(), activePlayer.Player.Server.Value);
                lock (ContainerLock)
                {
                    foreach (var item in players)
                    {
                        if (AllPlayers.TryGetValue(item.Name, out var player))
                        {
                            player.PlayerClass = item.PlayerClass;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
            }
            appDispatcher.DispatchUI(() =>
            {
                var spellsmissingclasses = spellWindowViewModel.SpellList
                .Where(a => !a.GroupName.StartsWith(" ") && a.SpellViewModelType == ViewModels.SpellWindow.SpellViewModelType.Spell)
                .Cast<SpellViewModel>()
                .ToList();
                var missingplayernames = spellsmissingclasses.Select(a => a.GroupName).Distinct().ToList();
                if (missingplayernames.Any())
                {
                    _ = Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            var playersapi = pigParseApi.GetPlayerData(missingplayernames, activePlayer.Player.Server.Value);
                            lock (ContainerLock)
                            {
                                foreach (var item in playersapi)
                                {
                                    if (AllPlayers.TryGetValue(item.Name, out var player))
                                    {
                                        player.PlayerClass = item.PlayerClass;
                                    }
                                    else
                                    {
                                        AllPlayers.Add(item.Name, item);
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
                        }
                    });
                }
                var players = new List<EQToolShared.APIModels.PlayerControllerModels.Player>();
                lock (ContainerLock)
                {
                    players = AllPlayers.Values.Where(a => missingplayernames.Contains(a.Name)).ToList();
                }
                foreach (var item in players)
                {
                    foreach (var missingclass in spellsmissingclasses.Where(a => a.GroupName == item.Name))
                    {
                        missingclass.TargetClass = item.PlayerClass;
                    }
                }
            });
        }

        private async Task UploadAfter(Task previous, List<EQToolShared.APIModels.PlayerControllerModels.Player> players, Servers server)
        {
            await previous;
            for (var attempt = 0; attempt < MaxUploadAttempts; attempt++)
            {
                if (await Task.Run(() => pigParseApi.SendPlayerData(players, server)))
                {
                    return;
                }
                await Task.Delay(UploadRetryDelay);
            }
        }

        // The latest /who wins, but what it leaves out (an anonymous player's level and class) stays known.
        private static void Merge(EQToolShared.APIModels.PlayerControllerModels.Player known, EQToolShared.APIModels.PlayerControllerModels.Player seen)
        {
            known.Level = seen.Level ?? known.Level;
            known.GuildName = string.IsNullOrWhiteSpace(seen.GuildName) ? known.GuildName : seen.GuildName;
            known.PlayerClass = seen.PlayerClass ?? known.PlayerClass;
        }

        private void LogParser_WhoPlayerEvent(object sender, WhoPlayerEvent e)
        {
            if (e.IsTest)
            {
                return;
            }

            if (activePlayer.Player != null && e.PlayerInfo.Name == activePlayer.Player.Name && !string.IsNullOrWhiteSpace(e.PlayerInfo.GuildName))
            {
                activePlayer.Player.GuildName = e.PlayerInfo.GuildName;
            }

            lock (ContainerLock)
            {
                if (AllPlayers.TryGetValue(e.PlayerInfo.Name, out var playerinfo))
                {
                    if (
                        (playerinfo.Level != e.PlayerInfo.Level && e.PlayerInfo.Level.HasValue) ||
                        (playerinfo.GuildName != e.PlayerInfo.GuildName && !string.IsNullOrWhiteSpace(e.PlayerInfo.GuildName)) ||
                        (playerinfo.PlayerClass != e.PlayerInfo.PlayerClass && e.PlayerInfo.PlayerClass.HasValue)
                        )
                    {
                        if (DirtyPlayers.TryGetValue(e.PlayerInfo.Name, out var waiting))
                        {
                            Merge(waiting, e.PlayerInfo);
                        }
                        else
                        {
                            Debug.WriteLine($"DirtyPlayer Add {e.PlayerInfo.Name}");
                            DirtyPlayers[e.PlayerInfo.Name] = e.PlayerInfo;
                        }
                    }
                    Merge(playerinfo, e.PlayerInfo);
                    Debug.WriteLine($"Updating {playerinfo.Name} {playerinfo.Level} {playerinfo.GuildName} {playerinfo.PlayerClass}");
                }
                else
                {
                    // a copy, as an upload reads e.PlayerInfo later without the lock
                    var known = new EQToolShared.APIModels.PlayerControllerModels.Player { Name = e.PlayerInfo.Name };
                    Merge(known, e.PlayerInfo);
                    AllPlayers.Add(e.PlayerInfo.Name, known);
                    if (!DirtyPlayers.ContainsKey(e.PlayerInfo.Name))
                    {
                        DirtyPlayers[e.PlayerInfo.Name] = e.PlayerInfo;
                        Debug.WriteLine($"DirtyPlayer Add {e.PlayerInfo.Name}");
                    }
                    Debug.WriteLine($"Adding {e.PlayerInfo.Name} {e.PlayerInfo.Level} {e.PlayerInfo.GuildName} {e.PlayerInfo.PlayerClass}");
                }
            }

        }
    }
}

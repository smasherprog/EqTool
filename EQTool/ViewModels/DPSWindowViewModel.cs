using EQTool.Models;
using EQTool.Services;
using EQToolShared;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace EQTool.ViewModels
{
    public class DPSWindowViewModel : INotifyPropertyChanged
    {
        private readonly IAppDispatcher appDispatcher;
        public DPSWindowViewModel(IAppDispatcher appDispatcher, ActivePlayer activePlayer, SessionPlayerDamage sessionPlayerDamage)
        {
            this.appDispatcher = appDispatcher;
            Title = "Dps Meter v" + App.Version;
            ActivePlayer = activePlayer;
            SessionPlayerDamage = sessionPlayerDamage;
        }

        public ObservableCollection<EntittyDPS> _EntityList = new ObservableCollection<EntittyDPS>();
        public ObservableCollection<EntittyDPS> EntityList
        {
            get => _EntityList;
            set
            {
                _EntityList = value;
                OnPropertyChanged();
            }
        }

        public void UpdateStuff()
        {
            OnPropertyChanged(nameof(EntityList));
        }

        private SessionPlayerDamage _LastPlayerDamage = null;
        public SessionPlayerDamage LastPlayerDamage
        {
            get => _LastPlayerDamage;
            set
            {
                _LastPlayerDamage = value;
                OnPropertyChanged();
            }
        }

        private SessionPlayerDamage _SessionPlayerDamage = null;
        public SessionPlayerDamage SessionPlayerDamage
        {
            get => _SessionPlayerDamage;
            set
            {
                _SessionPlayerDamage = value;
                OnPropertyChanged();
            }
        }

        private ActivePlayer _activePlayer = null;
        public ActivePlayer ActivePlayer
        {
            get => _activePlayer;
            set
            {
                _activePlayer = value;
                OnPropertyChanged();
            }
        }

        private string _Title = null;
        public string Title
        {
            get => _Title;
            set
            {
                _Title = value;
                OnPropertyChanged();
            }
        }

        public static bool ShouldRemove(DateTime now, DateTime? lastdmgdone, DateTime startime)
        {
            var lasttime = lastdmgdone.HasValue && lastdmgdone.Value > startime ? lastdmgdone.Value : startime;
            var timeup = Math.Abs((now - lasttime).TotalSeconds);
            return timeup > 40;
        }

        public void UpdateDPS()
        {
            appDispatcher.DispatchUI(() =>
            {
                var itemstormove = new List<EntittyDPS>();
                var now = DateTime.Now;
                var groups = _EntityList.GroupBy(a => a.TargetName).ToList();
                foreach (var item in _EntityList)
                {
                    if (ShouldRemove(now, item.LastDamageDone, item.StartTime))
                    {
                        itemstormove.Add(item);
                    }
                    else
                    {
                        item.UpdateDps();
                    }
                }

                foreach (var item in groups)
                {
                    var totaldmg = item.Sum(a => a.TotalDamage);
                    foreach (var e in item)
                    {
                        e.TargetTotalDamage = totaldmg;
                    }
                }
                foreach (var item in itemstormove)
                {
                    _ = EntityList.Remove(item);
                }

                var you = _EntityList.FirstOrDefault(a => a.SourceName == "You" && a.TotalSeconds > 20);
                if (you != null)
                {
                    if (ActivePlayer.Player != null)
                    {
                        ActivePlayer.Player.BestPlayerDamage.HighestDPS = Math.Max(ActivePlayer.Player.BestPlayerDamage.HighestDPS, you.DPS);
                        ActivePlayer.Player.BestPlayerDamage.TargetTotalDamage = Math.Max(ActivePlayer.Player.BestPlayerDamage.TargetTotalDamage, you.TotalDamage);
                        ActivePlayer.Player.BestPlayerDamage.HighestHit = Math.Max(ActivePlayer.Player.BestPlayerDamage.HighestHit, you.HighestHit);
                    }
                    //this.OnPropertyChanged(nameof(ActivePlayer));
                    SessionPlayerDamage.CurrentSessionPlayerDamage.HighestDPS = Math.Max(SessionPlayerDamage.CurrentSessionPlayerDamage.HighestDPS, you.DPS);
                    SessionPlayerDamage.CurrentSessionPlayerDamage.TargetTotalDamage = Math.Max(SessionPlayerDamage.CurrentSessionPlayerDamage.TargetTotalDamage, you.TotalDamage);
                    SessionPlayerDamage.CurrentSessionPlayerDamage.HighestHit = Math.Max(SessionPlayerDamage.CurrentSessionPlayerDamage.HighestHit, you.HighestHit);
                    //this.OnPropertyChanged(nameof(SessionPlayerDamage));
                }
                var view = (ListCollectionView)CollectionViewSource.GetDefaultView(EntityList);
                view.Refresh();
            });
        }

        // deathTime is the kill message's log time, so fight length is right even when the log is read late
        public void TargetDied(string target, DateTime deathTime)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                return;
            }

            appDispatcher.DispatchUI(() =>
            {
                var t = target.ToLower();
                var itemstoremove = EntityList.Where(a => a.TargetName.ToLower() == t).ToList();
                foreach (var item in itemstoremove)
                {
                    item.DeathTime = deathTime;
                }
            });
        }

        public void TryAdd(DamageEvent entity)
        {
            //when charmed pet and nps have the same name, everything is messed up
            if (entity == null || entity.AttackerName == entity.TargetName)
            {
                return;
            }

            appDispatcher.DispatchUI(() =>
            {
                var hit = new EntittyDPS.DamagePerTime
                {
                    TimeStamp = entity.TimeStamp,
                    Damage = entity.DamageDone
                };
                var item = EntityList.FirstOrDefault(a => a.SourceName == entity.AttackerName && a.TargetName == entity.TargetName && !a.DeathTime.HasValue);
                if (item == null)
                {
                    var istargetnpc = MasterNPCList.NPCs.Contains(entity.TargetName);
                    var issourcenpc = MasterNPCList.NPCs.Contains(entity.AttackerName);
                    item = new EntittyDPS
                    {
                        SourceName = entity.AttackerName,
                        TargetName = entity.TargetName,
                        StartTime = entity.TimeStamp,
                        TrailingDamage = entity.DamageDone,
                        SourceLevel = entity.LevelGuess,
                        TargetLevel = KnownLevel(entity.TargetName),
                        isSourceNpc = issourcenpc,
                        isTargetNpc = istargetnpc,
                    };
                    // the first hit goes into the hit list too, so the 12 second burst counts it
                    item.AddDamage(hit);
                    EntityList.Add(item);
                }
                else
                {
                    item.SourceLevel = entity.LevelGuess;
                    item.AddDamage(hit);
                }
                // the log capitalizes a mob's name at the start of a line ("An ancient shard wyvern hits")
                // but not mid-line ("slashes an ancient shard wyvern")
                foreach (var it in EntityList.Where(a => string.Equals(a.TargetName, entity.AttackerName, StringComparison.OrdinalIgnoreCase)))
                {
                    it.TargetLevel = entity.LevelGuess;
                }
            });
        }

        // the highest level guessed so far for this name, from its own hits or from rows aimed at it
        private int? KnownLevel(string name)
        {
            var asTarget = EntityList.Where(a => string.Equals(a.TargetName, name, StringComparison.OrdinalIgnoreCase)).Max(a => a.TargetLevel);
            var asSource = EntityList.Where(a => string.Equals(a.SourceName, name, StringComparison.OrdinalIgnoreCase)).Max(a => a.SourceLevel);
            if (!asTarget.HasValue)
            {
                return asSource;
            }
            return asSource.HasValue ? Math.Max(asTarget.Value, asSource.Value) : asTarget;
        }

        // Built from the rows when asked, not from the once-a-second totals, so the last second of
        // the fight (usually the killing blow) is in the total and everyone's percent.
        public string FightSummary(string targetName)
        {
            var rows = EntityList.Where(a => a.TargetName == targetName).OrderByDescending(a => a.TotalDamage).ToList();
            var total = rows.Sum(a => a.TotalDamage);
            var fights = rows.Select(a =>
            {
                var percent = total > 0 ? (int)(a.TotalDamage / (double)total * 100.0) : 0;
                return $"{a.SourceName} {percent}% DPS:{a.TotalDPS} DMG:{a.TotalDamage}";
            });
            return "Fight Details: " + targetName + " Dmg: " + total + "    " + string.Join(" / ", fights);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

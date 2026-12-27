using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace EQTool.ViewModels
{
    public class EntittyDPS : INotifyPropertyChanged
    {
        private string _SourceName = string.Empty;

        public string SourceName
        {
            get => _SourceName;
            set
            {
                _SourceName = value;
                OnPropertyChanged();
            }
        }

        // Level guesses come from how hard an NPC hits, so a higher guess replaces a lower one.
        // The attacker and the target each keep their own: on a row where an NPC fights an NPC
        // (a charmed pet hitting a mob) one shared level would show each one's level on the other.
        private int? _SourceLevel;

        public int? SourceLevel
        {
            get => _SourceLevel;
            set
            {
                if (value > _SourceLevel || (value.HasValue && !_SourceLevel.HasValue))
                {
                    _SourceLevel = value;
                    OnPropertyChanged(nameof(SourceName_and_Info));
                }
            }
        }

        private int? _TargetLevel;

        public int? TargetLevel
        {
            get => _TargetLevel;
            set
            {
                if (value > _TargetLevel || (value.HasValue && !_TargetLevel.HasValue))
                {
                    _TargetLevel = value;
                    OnPropertyChanged(nameof(TargetName_and_Info));
                }
            }
        }

        public string SourceName_and_Info
        {
            get
            {
                var ret = $"{_SourceName}";
                if (SourceLevel.HasValue && isSourceNpc)
                {
                    ret += $"  ({SourceLevel})";
                }

                ret += $"    {TotalSeconds} sec";
                return ret;
            }
        }

        public bool isTargetNpc { get; set; }

        public bool isSourceNpc { get; set; }

        public string TargetName_and_Info
        {
            get
            {
                var ret = _TargetName;
                if (TargetLevel.HasValue && isTargetNpc)
                {
                    ret += $"  ({TargetLevel})";
                }
                if (DeathTime.HasValue)
                {
                    ret += "  (Dead)";
                }
                ret += $"    {TotalSeconds} sec";
                return ret;
            }
        }


        private string _TargetName = string.Empty;

        public string TargetName
        {
            get => _TargetName;
            set
            {
                _TargetName = value;
                OnPropertyChanged();
            }
        }

        private DateTime? _DeathTime;

        public DateTime? DeathTime
        {
            get => _DeathTime;
            set
            {
                _DeathTime = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TargetName_and_Info));
                OnPropertyChanged(nameof(SourceName_and_Info));
            }
        }

        private DateTime _StartTime = DateTime.Now;

        public DateTime StartTime
        {
            get => _StartTime;
            set
            {
                _StartTime = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DPS));
                OnPropertyChanged(nameof(TotalSeconds));
            }
        }

        public void UpdateDps()
        {
            if (DeathTime.HasValue)
            {
                return;
            }

            if (Damage.Count > 0)
            {
                // hits are in log order, so walk back from the newest and stop at the first one
                // older than 12 seconds instead of adding up the whole fight every second
                var cutoff = DateTime.Now.AddSeconds(-12);
                var trailing = 0;
                for (var i = Damage.Count - 1; i >= 0 && Damage[i].TimeStamp >= cutoff; i--)
                {
                    trailing += Damage[i].Damage;
                }
                TrailingDamage = trailing;
            }

            OnPropertyChanged(nameof(TargetTotalDamage));
            OnPropertyChanged(nameof(DPS));
            OnPropertyChanged(nameof(TotalDPS));
            OnPropertyChanged(nameof(SourceName_and_Info));
        }

        // Fight length runs from this row's first hit to its last, counting both seconds (log times
        // only have whole seconds), so the clock stops when the hits stop: switching targets or a
        // mob running away no longer drags the fight's DPS down. Misses count as hits here.
        public int TotalSeconds
        {
            get
            {
                var lastHit = LastDamageDone;
                return lastHit.HasValue ? Math.Max(0, (int)(lastHit.Value - _StartTime).TotalSeconds) + 1 : 0;
            }
        }
        public DateTime? LastDamageDone => Damage.LastOrDefault()?.TimeStamp;

        public void AddDamage(DamagePerTime damage)
        {
            Damage.Add(damage);
            TotalDamage += damage.Damage;

            if (damage.Damage > HighestHit)
            {
                HighestHit = damage.Damage;
                OnPropertyChanged(nameof(HighestHit));
            }

            OnPropertyChanged(nameof(TotalDamage));
        }

        public class DamagePerTime
        {
            public DateTime TimeStamp { get; set; }

            public int Damage { get; set; }
        }

        private readonly List<DamagePerTime> Damage = new List<DamagePerTime>();

        public int TrailingDamage { get; set; } = 0;

        public int TotalDamage { get; set; }

        private int _TargetTotalDamage;

        public int TargetTotalDamage
        {
            get => _TargetTotalDamage;
            set
            {
                _TargetTotalDamage = value;
                if (_TargetTotalDamage > 0)
                {
                    PercentOfTotalDamage = (int)(TotalDamage / (double)_TargetTotalDamage * 100.0);
                    ProgressBarColor = new SolidColorBrush(GetColorFromRedYellowGreenGradient(PercentOfTotalDamage));
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressBarColor));
                OnPropertyChanged(nameof(PercentOfTotalDamage));
            }
        }

        private static System.Windows.Media.Color GetColorFromRedYellowGreenGradient(double percentage)
        {
            var red = (percentage > 50 ? 1 - (2 * (percentage - 50) / 100.0) : 1.0) * 255;
            var green = (percentage > 50 ? 1.0 : 2 * percentage / 100.0) * 200;
            var blue = 0.0;
            var r = System.Windows.Media.Color.FromArgb(50, (byte)red, (byte)green, (byte)blue);
            return r;
        }

        public int HighestHit { get; set; }
        public int PercentOfTotalDamage { get; set; }
        public SolidColorBrush ProgressBarColor { get; set; } = new SolidColorBrush(GetColorFromRedYellowGreenGradient(0));
        public int TotalDPS => (TotalDamage > 0 && TotalSeconds > 0) ? (int)(TotalDamage / (double)TotalSeconds) : 0;
        public int DPS => (TrailingDamage > 0) ? (int)(TrailingDamage / (double)12) : 0;
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

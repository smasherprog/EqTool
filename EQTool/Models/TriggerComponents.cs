using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EQTool.Models
{
    public enum TriggerAudioType
    {
        None,
        TextToSpeech,
        SoundFile
    }

    // What fires a trigger. Values are persisted as integers; triggers saved before this existed
    // have no value and load as LogLine.
    public enum TriggerEventType
    {
        LogLine = 0,
        Spell = 1
    }

    public enum TimerType
    {
        NoTimer,
        CountDown,
        CountUp,
        Stopwatch,
        RepeatingTimer
    }

    // What to do when a trigger matches again while its timer is already running.
    // Values are explicit so removing the old RestartTimerIfRunning (=2) doesn't renumber the
    // others — existing saved triggers persist these as integers.
    public enum TimerRestartBehavior
    {
        StartNewTimer = 0,
        RestartTimer = 1,
        DoNothing = 3
    }

    [Serializable]
    public abstract class TriggerNotifyBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        protected void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (!EqualityComparer<T>.Default.Equals(field, value))
            {
                field = value;
                OnPropertyChanged(name);
            }
        }
    }

    // Shared by the Basic, Timer Ending and Timer Ended tabs.
    [Serializable]
    public class TriggerOutput : TriggerNotifyBase
    {
        private bool _DisplayTextEnabled;
        public bool DisplayTextEnabled { get => _DisplayTextEnabled; set => Set(ref _DisplayTextEnabled, value); }

        private string _DisplayText = string.Empty;
        public string DisplayText { get => _DisplayText; set => Set(ref _DisplayText, value); }

        // ToHex converts the color names that older versions saved
        private string _DisplayTextColor = TriggerColors.ToHex("Red");
        public string DisplayTextColor { get => _DisplayTextColor; set => Set(ref _DisplayTextColor, TriggerColors.ToHex(value)); }


        public const int DefaultDisplayTextFontSize = 44;
        public static readonly List<int> DisplayTextFontSizes = new List<int>
        {
            12, 16, 20, 24, 28, 32, 36, 40, 44, 48
        };

        private int _DisplayTextFontSize = DefaultDisplayTextFontSize;
        public int DisplayTextFontSize { get => _DisplayTextFontSize; set => Set(ref _DisplayTextFontSize, value); }

        private TriggerAudioType _AudioType = TriggerAudioType.None;
        public TriggerAudioType AudioType
        {
            get => _AudioType;
            set
            {
                if (_AudioType != value)
                {
                    _AudioType = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsNoSound));
                    OnPropertyChanged(nameof(IsTextToSpeech));
                    OnPropertyChanged(nameof(IsSoundFile));
                }
            }
        }

        private string _TtsText = string.Empty;
        public string TtsText { get => _TtsText; set => Set(ref _TtsText, value); }

        private string _SoundFile = string.Empty;
        public string SoundFile { get => _SoundFile; set => Set(ref _SoundFile, value); }

        [Newtonsoft.Json.JsonIgnore]
        public bool IsNoSound
        {
            get => AudioType == TriggerAudioType.None;
            set { if (value) { AudioType = TriggerAudioType.None; } }
        }

        [Newtonsoft.Json.JsonIgnore]
        public bool IsTextToSpeech
        {
            get => AudioType == TriggerAudioType.TextToSpeech;
            set { if (value) { AudioType = TriggerAudioType.TextToSpeech; } }
        }

        [Newtonsoft.Json.JsonIgnore]
        public bool IsSoundFile
        {
            get => AudioType == TriggerAudioType.SoundFile;
            set { if (value) { AudioType = TriggerAudioType.SoundFile; } }
        }
    }

    [Serializable]
    public class TriggerTimer : TriggerNotifyBase
    {
        private TimerType _TimerType = TimerType.CountDown;
        public TimerType TimerType { get => _TimerType; set => Set(ref _TimerType, value); }

        private string _TimerName = string.Empty;
        public string TimerName { get => _TimerName; set => Set(ref _TimerName, value); }

        private int _Hours;
        public int Hours { get => _Hours; set => Set(ref _Hours, value); }

        private int _Minutes;
        public int Minutes { get => _Minutes; set => Set(ref _Minutes, value); }

        private int _Seconds;
        public int Seconds { get => _Seconds; set => Set(ref _Seconds, value); }

        private int _Milliseconds;
        public int Milliseconds { get => _Milliseconds; set => Set(ref _Milliseconds, value); }

        private TimerRestartBehavior _RestartBehavior = TimerRestartBehavior.StartNewTimer;
        public TimerRestartBehavior RestartBehavior { get => _RestartBehavior; set => Set(ref _RestartBehavior, value); }

        // ToHex converts the color names that older versions saved
        private string _BarColor = TriggerColors.ToHex("MediumPurple");
        public string BarColor { get => _BarColor; set => Set(ref _BarColor, TriggerColors.ToHex(value)); }

        // a timer has no icon of its own, so it borrows a spell's artwork by name
        private string _IconName = "Feign Death";
        public string IconName { get => _IconName; set => Set(ref _IconName, value); }

        private bool _ShowInOverlay;
        public bool ShowInOverlay { get => _ShowInOverlay; set => Set(ref _ShowInOverlay, value); }

        // Who the timer is on, e.g. "{target}": the timer is filed in that target's group in the
        // spell window, beside the spells cast on it. Placeholders are expanded from the match.
        // Empty = the Custom Timer group. Not exposed in the trigger editor; only built-in
        // definitions set it.
        private string _TargetName = string.Empty;
        public string TargetName { get => _TargetName; set => Set(ref _TargetName, value); }

        [Newtonsoft.Json.JsonIgnore]
        public TimeSpan Duration => new TimeSpan(0, Hours, Minutes, Seconds, Milliseconds);

        [Newtonsoft.Json.JsonIgnore]
        public bool IsEnabled => TimerType != TimerType.NoTimer;
    }

    [Serializable]
    public class TriggerTimerEnding : TriggerNotifyBase
    {
        private bool _Enabled;
        public bool Enabled { get => _Enabled; set => Set(ref _Enabled, value); }

        private int _Hours;
        public int Hours { get => _Hours; set => Set(ref _Hours, value); }

        private int _Minutes;
        public int Minutes { get => _Minutes; set => Set(ref _Minutes, value); }

        private int _Seconds = 1;
        public int Seconds { get => _Seconds; set => Set(ref _Seconds, value); }

        public TriggerOutput Output { get; set; } = new TriggerOutput();

        [Newtonsoft.Json.JsonIgnore]
        public TimeSpan Threshold => new TimeSpan(0, Hours, Minutes, Seconds);
    }

    [Serializable]
    public class TriggerTimerEnded : TriggerNotifyBase
    {
        private bool _Enabled;
        public bool Enabled { get => _Enabled; set => Set(ref _Enabled, value); }

        public TriggerOutput Output { get; set; } = new TriggerOutput();
    }

    // Enabling reset also enables counting and display for this trigger.
    [Serializable]
    public class TriggerCounter : TriggerNotifyBase
    {
        private bool _ResetEnabled;
        public bool ResetEnabled { get => _ResetEnabled; set => Set(ref _ResetEnabled, value); }

        private int _Hours;
        public int Hours { get => _Hours; set => Set(ref _Hours, value); }

        private int _Minutes;
        public int Minutes { get => _Minutes; set => Set(ref _Minutes, value); }

        private int _Seconds;
        public int Seconds { get => _Seconds; set => Set(ref _Seconds, value); }

        [Newtonsoft.Json.JsonIgnore]
        public TimeSpan ResetAfter => new TimeSpan(0, Hours, Minutes, Seconds);
    }
}

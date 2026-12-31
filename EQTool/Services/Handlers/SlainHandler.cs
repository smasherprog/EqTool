using EQTool.Models;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace EQTool.Services.Handlers
{
    public class SlainHandler : BaseHandler
    {
        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly TriggerTimerManager triggerTimerManager;
        private readonly PlayerTrackerService playerTrackerService;
        private readonly EQSpells spells;
        private readonly FightHistory fightHistory;
        private readonly List<string> POSBoss = new List<string>()
        {
            "a Thunder Spirit Princess",
            "Protector of Sky",
            "Gorgalosk",
            "Keeper of Souls",
            "The Spiroc Lord",
            "Bazzt Zzzt",
            "Sister of the Spire"
        };

        // A kill logs its slain, faction and experience messages in that order, on lines right after each
        // other. Together they are one death, so this keeps what the current kill has logged so far.
        private readonly List<string> FactionMessages = new List<string>();
        private bool ExpMessage = false;
        private int LineNumber = -100;//just some value that can never exist
        private bool AlreadyEmitted = false;
        private DateTime LastMessageTime;

        // When your target dies, this is logged just before its slain message. It's also logged when the
        // target goes out of range, or dies without a slain message.
        private const string LostTargetMessage = "You have lost your target.";
        private DateTime? lostTargetTime = null;

        public SlainHandler(
            PlayerTrackerService playerTrackerService,
            EQSpells spells,
            FightHistory fightHistory,
            SpellWindowViewModel spellWindowViewModel,
            TriggerTimerManager triggerTimerManager,
            BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            this.triggerTimerManager = triggerTimerManager;
            this.fightHistory = fightHistory;
            this.spells = spells;
            this.playerTrackerService = playerTrackerService;
            this.spellWindowViewModel = spellWindowViewModel;
            logEvents.SlainEvent += LogEvents_SlainEvent;
            logEvents.FactionEvent += LogEvents_FactionEvent;
            logEvents.ExpGainedEvent += LogEvents_ExperienceGainedEvent;
            logEvents.BeforePlayerChangedEvent += LogEvents_PayerChangedEvent;
            logEvents.LineEvent += LogEvents_LineEvent;
        }

        private void LogEvents_LineEvent(object sender, LineEvent e)
        {
            if (e.LineCounter - 1 == LineNumber)
            {
                EndKill(e);
            }

            if (e.Line == LostTargetMessage && UsesQuillmaneTimers)
            {
                AddQuillmaneTimer();
                lostTargetTime = e.TimeStamp;
            }
        }

        private void LogEvents_PayerChangedEvent(object sender, BeforePlayerChangedEvent e)
        {
            Reset();
        }

        private void Reset()
        {
            LineNumber = -100;
            FactionMessages.Clear();
            ExpMessage = AlreadyEmitted = false;
        }

        // The current kill has logged everything, as e is the first line after it. A kill whose slain
        // message wasn't seen (it was too far away) is only known by its other messages.
        private void EndKill(BaseLogParseEvent e)
        {
            if (!AlreadyEmitted && (ExpMessage || FactionMessages.Any()))
            {
                DoEvent(new ConfirmedDeathEvent
                {
                    Killer = EQSpells.You,
                    Victim = ExpMessage ? "Exp Slain" : "Faction Slain",
                    Line = e.Line,
                    LineCounter = e.LineCounter,
                    TimeStamp = LastMessageTime,
                    IsTest = e.IsTest,
                }, true);
            }
            Reset();
        }

        private void LogEvents_ExperienceGainedEvent(object sender, ExpGainedEvent e)
        {
            if (ExpMessage)
            {
                EndKill(e);
            }
            ExpMessage = true;
            LineNumber = e.LineCounter;
            LastMessageTime = e.TimeStamp;
        }

        private void LogEvents_FactionEvent(object sender, FactionEvent e)
        {
            if ((FactionMessages.Any() && FactionMessages[0] == e.Line) || FactionMessages.Count == 6)
            {
                EndKill(e);
            }
            FactionMessages.Add(e.Line);
            LineNumber = e.LineCounter;
            LastMessageTime = e.TimeStamp;
        }

        private void LogEvents_SlainEvent(object sender, SlainEvent e)
        {
            if (e.Victim == EQSpells.You)
            {
                return;
            }

            // A player's death gives no faction or experience, so messages around it are from another kill.
            if (!IsPlayerDeath(e))
            {
                if (AlreadyEmitted)
                {
                    EndKill(e);
                }
                AlreadyEmitted = true;
            }
            LineNumber = e.LineCounter;
            DoEvent(new ConfirmedDeathEvent
            {
                Killer = e.Killer,
                Victim = e.Victim,
                Line = e.Line,
                LineCounter = e.LineCounter,
                TimeStamp = e.TimeStamp,
                IsTest = e.IsTest,
            }, false);
        }

        // Players that /who hasn't shown yet are told apart by their name: only letters, and no NPC has it.
        private bool IsPlayerDeath(SlainEvent e)
        {
            return e.Killer != EQSpells.You &&
                (playerTrackerService.IsPlayer(e.Victim) || (e.Victim.All(char.IsLetter) && !MasterNPCList.NPCs.Contains(e.Victim)));
        }

        private int deathcounter = 1;

        public void DoEvent(ConfirmedDeathEvent e, bool guess)
        {
            fightHistory.Remove(e.Victim, e.TimeStamp);
            logEvents.Handle(e);
            if (playerTrackerService.IsPlayer(e.Victim))
            {
                return;
            }

            // before the check below, as the NPC list doesn't have every mob and all of them start this timer
            if (UsesQuillmaneTimers && (guess || MasterNPCList.IsNpc(e.Victim)))
            {
                // if this kill is why you lost your target, that has already started its timer
                if (lostTargetTime == null || (e.TimeStamp - lostTargetTime.Value).Duration() > TimeSpan.FromSeconds(1))
                {
                    AddQuillmaneTimer();
                }
                lostTargetTime = null;
            }

            var isnpc = MasterNPCList.NPCs.Contains(e.Victim);
            if (!isnpc && !guess)
            {
                return;
            }
            var zonetimer = ZoneSpawnTimes.GetSpawnTime(e.Victim, activePlayer?.Player?.Zone);
            _ = spells.AllSpells.TryGetValue("Disease Cloud", out var spell);
            var add = new TimerViewModel
            {
                Name = "--Dead-- " + e.Victim,
                TotalDuration = TimeSpan.FromSeconds((int)zonetimer.TotalSeconds),
                TotalRemainingDuration = TimeSpan.FromSeconds((int)zonetimer.TotalSeconds),
                ExpiredLingerDuration = TimeSpan.FromMinutes(2),
                Icon = spell.SpellIcon,
                Rect = spell.Rect,
                PercentLeft = 100,
                GroupName = CustomTimer.CustomerTime,
                ProgressBarColor = Brushes.LightSalmon
            };

            appDispatcher.DispatchUI(() =>
            {
                var grpname = e.Victim;
                if (isnpc)
                {
                    grpname = " " + grpname;
                }
                var grp = spellWindowViewModel.SpellList.Where(a => string.Equals(a.GroupName, grpname, StringComparison.OrdinalIgnoreCase)).ToList();

                if (activePlayer?.Player?.TimerRecastSetting == TimerRecast.StartNewTimer)
                {
                    // in StartNewTimer mode, other same-named mobs may still be alive with their own copies of these timers.
                    // Only remove one copy of each timer -- the one closest to expiring, since the mob that just died is
                    // presumed to be the one that was engaged first.
                    grp = grp.GroupBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
                        .Select(g => g.OrderBy(a => (a as TimerViewModel)?.TotalRemainingDuration ?? TimeSpan.Zero).First())
                        .ToList();
                }

                foreach (var item in grp)
                {
                    _ = spellWindowViewModel.SpellList.Remove(item);
                    triggerTimerManager.Remove(item);
                }

                var exisitngdeathentry = spellWindowViewModel.SpellList.FirstOrDefault(a => string.Equals(a.Name, add.Name, StringComparison.OrdinalIgnoreCase) && CustomTimer.CustomerTime == a.GroupName);
                if (exisitngdeathentry != null)
                {
                    deathcounter = ++deathcounter > 999 ? 1 : deathcounter;
                    add.Name += "_" + deathcounter;
                }

                spellWindowViewModel.TryAdd(add);
                if (POSBoss.Any(a => string.Equals(a, e.Victim, StringComparison.OrdinalIgnoreCase)))
                {
                    add = new TimerViewModel
                    {
                        Name = "--Sirran the Lunatic-- ",
                        TotalDuration = TimeSpan.FromMinutes(15),
                        TotalRemainingDuration = TimeSpan.FromMinutes(15),
                        Icon = spell.SpellIcon,
                        Rect = spell.Rect,
                        PercentLeft = 100,
                        GroupName = CustomTimer.CustomerTime,
                        ProgressBarColor = Brushes.LightSkyBlue
                    };
                    spellWindowViewModel.TryAdd(add, false);
                }
            });
        }

        private const int QuillmaneTimerMinLevel = 45;

        private bool UsesQuillmaneTimers => activePlayer?.Player?.Zone == "southkarana" && activePlayer.Player.Level >= QuillmaneTimerMinLevel;

        // Each kill gets its own timer, so ones already running are left alone.
        private void AddQuillmaneTimer()
        {
            _ = spells.AllSpells.TryGetValue("Disease Cloud", out var spell);
            var duration = TimeSpan.FromSeconds(78);
            spellWindowViewModel.TryAdd(new TimerViewModel
            {
                Name = "Quillmane Timer",
                TotalDuration = duration,
                TotalRemainingDuration = duration,
                Icon = spell.SpellIcon,
                Rect = spell.Rect,
                PercentLeft = 100,
                GroupName = CustomTimer.CustomerTime,
                ProgressBarColor = Brushes.LightSkyBlue
            }, allowDuplicates: true);
        }
    }
}

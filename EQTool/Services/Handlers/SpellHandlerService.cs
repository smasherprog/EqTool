using EQTool.Models;
using EQTool.ViewModels;
using EQTool.ViewModels.SpellWindow;
using EQToolShared;
using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace EQTool.Services.Handlers
{
    public class SpellHandlerService
    {
        // spells with long recast times, that need a cooldown timer
        public static readonly List<string> SpellsThatNeedTimers = new List<string>()
        {
            "Dictate",
            "Divine Aura",
            "Divine Barrier",
            "Harmshield",
            "Quivering Veil of Xarn",
            "Harvest",
            "Boon of the Garou",
            "Theft of Thought"
        };

        public static readonly List<string> DASpells = new List<string>()
        {
            "Divine Aura",
            "Divine Barrier",
            "Harmshield",
            "Quivering Veil of Xarn"
        };

        // spells that we wish to count how many times they have been cast
        public static readonly List<string> SpellsThatNeedCounts = new List<string>()
        {
            "Mana Sieve",
            "LowerElement",
            "Concussion",
            "Flame Lick",
            "Jolt",
            "Cinder Jolt",
            "Rage of Vallon",
            "Waves of the Deep Sea",
            "Anarchy",
            "Breath of the Sea",
            "Frostbite",
            "Judgment of Ice",
            "Storm Strike",
            "Shrieking Howl",
            "Static Strike",
            "Rage of Zek",
            "Blinding Luminance",
            "Flash of Light"
        };
        public static readonly List<string> BardSpellsThatNeedResists = new List<string>()
        {
            "Chords of Dissonance",
            "Denon's Disruptive Discord",
            "Selo's Chords of Cessation",
            "Selo's Assonant Strane"
        };

        // all the charm spells
        public static List<string> AllCharmSpells = new List<string>()
        {
            "Dictate",
            "Charm",
            "Beguile",
            "Cajoling Whispers",
            "Allure",
            "Boltran`s Agacerie",
            "Befriend Animal",
            "Charm Animals",
            "Beguile Plants",
            "Beguile Animals",
            "Allure of the Wild",
            "Call of Karana",
            "Tunare's Request",
            "Dominate Undead",
            "Beguile Undead",
            "Cajole Undead",
            "Thrall of Bones",
            "Enslave Death"
        };

        private readonly SpellWindowViewModel spellWindowViewModel;
        private readonly ActivePlayer activePlayer;
        private readonly PlayerTrackerService playerTrackerService;
        private readonly LogEvents logEvents;
        private readonly EQSpells spells;

        public SpellHandlerService(PlayerTrackerService playerTrackerService, SpellWindowViewModel spellWindowViewModel, ActivePlayer activePlayer, LogEvents logEvents, EQSpells spells)
        {
            this.playerTrackerService = playerTrackerService;
            this.spellWindowViewModel = spellWindowViewModel;
            this.activePlayer = activePlayer;
            this.logEvents = logEvents;
            this.spells = spells;
        }

        // A discipline's reuse at its user's level: yours at your class and level, anyone else's at
        // their tracked class and level, taken as 60 when it isn't known (disciplines are mostly
        // seen in raids). See P99Disciplines.Reuse.
        private TimeSpan DisciplineReuse(Spell spell, string targetName, PlayerClasses? targetClass)
        {
            var isYou = targetName == EQSpells.SpaceYou;
            var playerClass = isYou ? activePlayer.Player?.PlayerClass : targetClass;
            var playerLevel = isYou ? activePlayer.Player?.Level : playerTrackerService.GetPlayer(targetName)?.Level;
            var levelObtained = P99Disciplines.LevelObtained(P99Disciplines.Levels(spells, spell.name), playerClass);
            if (!levelObtained.HasValue)
            {
                return TimeSpan.FromMilliseconds(spell.recastTime);
            }
            return P99Disciplines.Reuse(spell, levelObtained.Value, playerLevel ?? P99Disciplines.MaxLevel);
        }

        public void Handle(Spell spell, string targetName, int delayOffset, DateTime timestamp)
        {
            var targetclass = playerTrackerService.GetPlayer(targetName)?.PlayerClass;
            var grpname = targetName;
            var isnpc = false;
            if (MasterNPCList.NPCs.Contains(grpname.Trim()))
            {
                grpname = " " + grpname.Trim();
                isnpc = true;
            }
            var spellname = spell.name;
            var isDiscipline = P99Disciplines.IsDiscipline(spellname);
            if (SpellsThatNeedTimers.Any(a => string.Equals(spell.name, a, StringComparison.OrdinalIgnoreCase)))
            {
                spellWindowViewModel.TryAdd(new SpellViewModel
                {
                    PercentLeft = 100,
                    GroupName = spellname == "Theft of Thought" ? EQSpells.SpaceYou : targetName,
                    TargetClass = targetclass,
                    Name = $"{spellname} Cooldown",
                    Rect = spell.Rect,
                    Icon = spell.SpellIcon,
                    TotalDuration = TimeSpan.FromSeconds((int)((spell.recastTime + delayOffset) / 1000.0)),
                    TotalRemainingDuration = TimeSpan.FromSeconds((int)((spell.recastTime + delayOffset) / 1000.0)),
                    UpdatedDateTime = DateTime.Now,
                    IsTargetPlayer = !isnpc,
                    BenefitDetriment = EQToolShared.Enums.SpellBenefitDetriment.Cooldown,
                    Classes = spell.Classes,
                    SpellType = spell.SpellType
                });
                if (DASpells.Any(a => string.Equals(spell.name, a, StringComparison.OrdinalIgnoreCase)))
                {
                    logEvents.Handle(new TimerBarEvent
                    {
                        Name = $"DA Timer",
                        TotalSeconds = 18
                    });
                }
            }
            else if (isDiscipline)
            {
                var cooldown = DisciplineReuse(spell, targetName, targetclass) + TimeSpan.FromMilliseconds(delayOffset);
                var spellCooldown = new SpellViewModel
                {
                    PercentLeft = 100,
                    GroupName = targetName,
                    TargetClass = targetclass,
                    Name = spellname + " Cooldown",
                    Rect = spell.Rect,
                    Icon = spell.SpellIcon,
                    TotalDuration = cooldown,
                    TotalRemainingDuration = cooldown,
                    UpdatedDateTime = DateTime.Now,
                    IsTargetPlayer = true,
                    BenefitDetriment = EQToolShared.Enums.SpellBenefitDetriment.Cooldown,
                    Classes = spell.Classes,
                    SpellType = spell.SpellType
                };
                spellWindowViewModel.TryAdd(spellCooldown);
            }

            var landedDuration = TimeSpan.Zero;
            var needscount = SpellsThatNeedCounts.Contains(spellname);
            if (needscount)
            {
                var vm = new CounterViewModel
                {
                    IsTargetPlayer = !isnpc,
                    UpdatedDateTime = DateTime.Now,
                    GroupName = grpname,
                    TargetClass = targetclass,
                    Name = $"{spellname}",
                    Rect = spell.Rect,
                    Icon = spell.SpellIcon,
                    Count = 1,
                    ProgressBarColor = Brushes.OrangeRed
                };
                spellWindowViewModel.TryAdd(vm);
            }
            else
            {
                var spellduration = P99Disciplines.Duration(spellname)
                    ?? TimeSpan.FromSeconds(SpellDurations.GetDuration_inSeconds(spell, activePlayer.Player?.PlayerClass, activePlayer.Player?.Level));
                spellduration = spellduration.Add(TimeSpan.FromMilliseconds(delayOffset));
                if (spellduration.TotalSeconds > 0 && isDiscipline)
                {
                    // an active discipline always goes in the Custom Timer group, whoever used it; its cooldown
                    // stays with the person who used it (above). Another's carries their name to keep it apart from yours.
                    var isYou = targetName == EQSpells.SpaceYou;
                    if (isYou)
                    {
                        // only your own also counts down in the overlay, until it's done
                        logEvents.Handle(new TimerBarEvent
                        {
                            Name = spellname,
                            TotalSeconds = (int)spellduration.TotalSeconds,
                            BarColor = Brushes.Orange
                        });
                    }
                    spellWindowViewModel.TryAdd(new DisciplineTimerViewModel
                    {
                        IsYou = isYou,
                        GroupName = CustomTimer.CustomerTime,
                        Name = isYou ? spellname : $"{spellname} ({targetName.Trim()})",
                        Rect = spell.Rect,
                        Icon = spell.SpellIcon,
                        TotalDuration = spellduration,
                        TotalRemainingDuration = spellduration,
                        UpdatedDateTime = DateTime.Now,
                        ProgressBarColor = Brushes.Orange
                    });
                    landedDuration = spellduration;
                }
                else if (spellduration.TotalSeconds > 0)
                {
                    // the only time we don't want to overWrite is 
                    //  - target is NPC, and
                    //  - detrimental spell, and
                    //  - TimerRecast in StartNewTimer mode
                    var overWrite = true;
                    if (isnpc == true)
                    {
                        if (spell.benefit_detriment == EQToolShared.Enums.SpellBenefitDetriment.Detrimental)
                        {
                            // add an extra tick to duration, to ensure PigParse timers don't expire before the "Your XXX spell has worn off" message
                            spellduration = spellduration.Add(TimeSpan.FromMilliseconds(6000));

                            if (activePlayer?.Player?.TimerRecastSetting == TimerRecast.StartNewTimer)
                            {
                                overWrite = false;
                            }
                        }
                    }

                    var vm = new SpellViewModel
                    {
                        IsTargetPlayer = !isnpc,
                        UpdatedDateTime = DateTime.Now,
                        PercentLeft = 100,
                        BenefitDetriment = spell.benefit_detriment,
                        SpellType = spell.SpellType,
                        GroupName = grpname,
                        TargetClass = targetclass,
                        Name = spellname,
                        Rect = spell.Rect,
                        Icon = spell.SpellIcon,
                        Classes = spell.Classes,
                        TotalDuration = spellduration,
                        TotalRemainingDuration = spellduration
                    };

                    spellWindowViewModel.TryAdd(vm, overWrite);
                    landedDuration = spellduration;
                }
            }

            // Charms never log a landing, so they reach here guessed from the cast and filed under
            // " You " for the spell window. They land on someone else, though.
            if (targetName != EQSpells.SpaceYou || AllCharmSpells.Any(a => string.Equals(spell.name, a, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            logEvents.Handle(new SpellLandedEvent
            {
                Spell = spell,
                Duration = landedDuration,
                TimeStamp = timestamp
            });
        }
    }
}

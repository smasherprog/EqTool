using EQTool.Models;
using EQTool.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace EQTool.Services.Parsing
{
    public class YouFinishCasting_SpellCastOnYou_Parser : IEqLogParser
    {
        private const string protectedPattern = @"^You try to cast a spell on (?<target_name>[\w ]+)\, but they are protected\.";
        private readonly Regex protectedRegex = new Regex(protectedPattern, RegexOptions.Compiled);

        private readonly LogEvents logEvents;
        private readonly ActivePlayer activePlayer;
        private readonly EQSpells spells;
        private readonly SpellDurations spellDurations;
        private readonly DebugOutput debugOutput;

        private readonly List<string> IgnoreSpellsForGuesses = new List<string>(){
            "Tigir's Insects"
        };

        public YouFinishCasting_SpellCastOnYou_Parser(SpellDurations spellDurations, LogEvents logEvents, ActivePlayer activePlayer, EQSpells spells, DebugOutput debugOutput)
        {
            this.debugOutput = debugOutput;
            this.spellDurations = spellDurations;
            this.logEvents = logEvents;
            this.activePlayer = activePlayer;
            this.spells = spells;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            var userCastingSpell = activePlayer.UserCastingSpell;
            var userCastSpellDateTime = activePlayer.UserCastSpellDateTime;
            if (userCastingSpell != null && userCastSpellDateTime != null)
            {
                var dt = timestamp - userCastSpellDateTime.Value;
                if (dt.TotalMilliseconds >= (userCastingSpell.casttime - 600))
                {
                    if (line == userCastingSpell.cast_on_you)
                    {
                        debugOutput.WriteLine($"{userCastingSpell.name} Message: {line}", OutputType.Spells);
                        logEvents.Handle(new YouFinishCastingEvent
                        {
                            Spell = userCastingSpell,
                            TargetName = EQSpells.SpaceYou,
                            TimeStamp = timestamp,
                            Line = line,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                        return true;
                    }
                    else if (!string.IsNullOrWhiteSpace(userCastingSpell.cast_on_other) && line.EndsWith(userCastingSpell.cast_on_other))
                    {
                        var targetname = line.Replace(userCastingSpell.cast_on_other, string.Empty).Trim();
                        debugOutput.WriteLine($"{userCastingSpell.name} Message: {line}", OutputType.Spells);
                        logEvents.Handle(new YouFinishCastingEvent
                        {
                            Spell = userCastingSpell,
                            TargetName = targetname,
                            TimeStamp = timestamp,
                            Line = line,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                        return true;
                    }
                    else if (userCastingSpell.name == "Theft of Thought" && line == "Your target has no mana to affect")
                    {
                        debugOutput.WriteLine($"{userCastingSpell.name} Message: {line}", OutputType.Spells);
                        logEvents.Handle(new YourSpellInterruptedEvent
                        {
                            TimeStamp = timestamp,
                            Line = line,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                        return true;
                    }

                    var match = protectedRegex.Match(line);
                    if (match.Success)
                    {
                        debugOutput.WriteLine($"{userCastingSpell.name} Message: {line}", OutputType.Spells);
                        logEvents.Handle(new ResistSpellEvent
                        {
                            Spell = userCastingSpell,
                            isYou = false,
                            TimeStamp = timestamp,
                            Line = line,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                        return true;
                    }
                }
            }

            if (line.EndsWith(".."))
            {
                line = line.Substring(0, line.Length - 1);
            }

            if (spells.CastOnYouSpells.TryGetValue(line, out var foundspells))
            {
                foundspells = foundspells.Where(a => !IgnoreSpellsForGuesses.Contains(a.name)).ToList();
                var foundspell = spellDurations.MatchDragonRoar(foundspells, timestamp);
                if (foundspell != null)
                {
                    debugOutput.WriteLine($"{foundspell.name} Message: {line}", OutputType.Spells);
                    logEvents.Handle(new DragonRoarEvent
                    {
                        Spell = foundspell,
                        TimeStamp = timestamp,
                        Line = line,
                        LineCounter = lineCounter,
                        IsTest = isTest
                    });
                    return true;
                }
                foundspell = spellDurations.MatchClosestLevelToSpell(foundspells, timestamp);
                if (foundspell != null)
                {
                    debugOutput.WriteLine($"{foundspell.name} Message: {line}", OutputType.Spells);
                    // before the cast event, so the discipline's cooldown is figured at the detected level
                    DetectFromDiscipline(foundspell, timestamp, line, lineCounter, isTest);
                    logEvents.Handle(new SpellCastOnYouEvent
                    {
                        Spell = foundspell,
                        TimeStamp = timestamp,
                        Line = line,
                        LineCounter = lineCounter,
                        IsTest = isTest
                    });
                    return true;
                }
            }

            return false;
        }

        // A discipline's "on you" message means the player used it, so has it: one only a single
        // class gets gives the class, and the level it's obtained at is a floor on the player's level
        // (PlayerLevelDetectionHandler only ever raises the level).
        private void DetectFromDiscipline(Spell spell, DateTime timestamp, string line, int lineCounter, bool isTest)
        {
            var player = activePlayer.Player;
            if (player == null || !P99Disciplines.IsDiscipline(spell.name))
            {
                return;
            }

            var levels = P99Disciplines.Levels(spells, spell.name);
            var playerClass = player.PlayerClass;
            if (levels.Count == 1)
            {
                playerClass = levels.Keys.First();
                logEvents.Handle(new ClassDetectedEvent { TimeStamp = timestamp, LineCounter = lineCounter, Line = line, PlayerClass = playerClass.Value, IsTest = isTest });
            }

            var level = P99Disciplines.LevelObtained(levels, playerClass);
            if (level.HasValue)
            {
                logEvents.Handle(new PlayerLevelDetectionEvent { TimeStamp = timestamp, LineCounter = lineCounter, Line = line, PlayerLevel = level.Value, IsTest = isTest });
            }
        }
    }
}
using EQTool.Models;
using EQTool.ViewModels;
using EQToolShared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQTool.Services.Parsing
{
    public class SpellCastOnOtherParser : IEqLogParser
    {
        private readonly LogEvents logEvents;
        private readonly EQSpells spells;
        private readonly SpellDurations spellDurations;
        private readonly DebugOutput debugOutput;
        private readonly ActivePlayer activePlayer;
        private readonly List<string> IgnoreSpellsForGuesses = new List<string>(){
            "Tigir's Insects"
        };
        private readonly Spell DragonRoar;

        public SpellCastOnOtherParser(SpellDurations spellDurations, LogEvents logEvents, EQSpells spells, DebugOutput debugOutput, ActivePlayer activePlayer)
        {
            this.debugOutput = debugOutput;
            this.spellDurations = spellDurations;
            this.logEvents = logEvents;
            this.spells = spells;
            this.activePlayer = activePlayer;
            _ = this.spells.AllSpells.TryGetValue("Dragon Roar", out DragonRoar);
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            return HandleBestGuessSpell(line, timestamp, lineCounter, isTest);
        }
        private bool HandleBestGuessSpell(string message, DateTime timestamp, int lineCounter, bool isTest)
        {
            if (message.StartsWith("Your "))
            {
                return false;
            }
            if (message == "You lose control of yourself!")
            {
                debugOutput.WriteLine($"{DragonRoar.name} Message: {message}", OutputType.Spells);
                logEvents.Handle(new DragonRoarEvent
                {
                    Spell = DragonRoar,
                    TimeStamp = timestamp,
                    Line = message,
                    LineCounter = lineCounter,
                    IsTest = isTest
                });
                return true;
            }

            var removename = message.IndexOf("'");
            if (removename != -1)
            {
                var spellmessage = message.Substring(removename).Trim();
                if (spells.CastOtherSpells.TryGetValue(spellmessage, out var foundspells))
                {
                    var foundspell = spellDurations.MatchDragonRoar(foundspells, timestamp);
                    if (foundspell != null)
                    {
                        debugOutput.WriteLine($"{foundspell.name} Message: {message}", OutputType.Spells);
                        logEvents.Handle(new DragonRoarEvent
                        {
                            Spell = foundspell,
                            TimeStamp = timestamp,
                            Line = message,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                        return true;
                    }

                    var targetname = message.Replace(foundspells.FirstOrDefault().cast_on_other, string.Empty).Trim();
                    var spellsfound = string.Join(",", foundspells.Select(a => a.name));
                    debugOutput.WriteLine($"{spellsfound} Message: {message}", OutputType.Spells);
                    logEvents.Handle(new SpellCastOnOtherEvent
                    {
                        Spells = foundspells,
                        TargetName = targetname,
                        TimeStamp = timestamp,
                        Line = message,
                        LineCounter = lineCounter,
                        IsTest = isTest
                    });
                    return true;
                }
            }

            var userCastingSpell = activePlayer.UserCastingSpell;
            var userCastSpellDateTime = activePlayer.UserCastSpellDateTime;
            if (userCastingSpell != null && userCastSpellDateTime != null)
            {
                if (message == userCastingSpell.cast_on_you)
                {
                    debugOutput.WriteLine($"Casting on yourself Detected for {userCastingSpell.name}", OutputType.Spells);
                    logEvents.Handle(new YouFinishCastingEvent
                    {
                        Spell = userCastingSpell,
                        TargetName = EQSpells.SpaceYou,
                        TimeStamp = timestamp,
                        Line = message,
                        LineCounter = lineCounter,
                        IsTest = isTest
                    });
                    return true;
                }
                else if (!string.IsNullOrWhiteSpace(userCastingSpell.cast_on_other) && message.EndsWith(userCastingSpell.cast_on_other))
                {
                    logEvents.Handle(new SpellCastOnOtherEvent
                    {
                        Spells = new List<Spell>() { userCastingSpell },
                        TargetName = message.Replace(userCastingSpell.cast_on_other, string.Empty).Trim(),
                        TimeStamp = timestamp,
                        Line = message,
                        LineCounter = lineCounter,
                        IsTest = isTest
                    });
                    return true;
                }
            }

            removename = 0;
            const int maxspaces = 5;
            for (var i = 0; i < maxspaces; i++)
            {
                if (removename > message.Length)
                {
                    break;
                }
                removename = message.IndexOf(" ", removename + 1);
                if (removename != -1)
                {
                    var firstpart = message.Substring(0, removename + 1).Trim();
                    var spellmessage = message.Substring(removename).Trim();
                    var matchedspell = Match(spellmessage, firstpart, timestamp, message, lineCounter, isTest);
                    if (matchedspell)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool Match(string spellmessage, string targetname, DateTime timestamp, string message, int lineCounter, bool isTest)
        {
            if (spells.CastOtherSpells.TryGetValue(spellmessage, out var foundspells))
            {
                foundspells = foundspells.Where(a => (!IgnoreSpellsForGuesses.Contains(a.name) && a.SpellType != SpellType.TargetedAreaofEffect) || string.Equals(a.name, "Wake of Tranquility", StringComparison.OrdinalIgnoreCase)).ToList(); //TODO: Verify that the WoT check is actually still necessary after the YouFinishCasting AoE improvements. Might not be? But maybe for other casters?
                if (!foundspells.Any())
                {
                    return false;
                }

                var spellsfound = string.Join(",", foundspells.Select(a => a.name));
                if (MasterNPCList.NPCs.Contains(targetname))
                {
                    _ = foundspells.RemoveAll(a => a.name == "Tsunami");
                    targetname = " " + targetname;
                }
                else
                {
                    _ = foundspells.RemoveAll(a => a.name == "Waves of the Deep Sea");
                }
                var mailisment = foundspells.FirstOrDefault(a => a.name == "Malisement");
                //not a good way to handle this, but if your a wizard, you should probably see the flux staff
                if (activePlayer.Player.PlayerClass == EQToolShared.Enums.PlayerClasses.Wizard && mailisment != null)
                {
                    _ = foundspells.Remove(mailisment);
                }
                debugOutput.WriteLine($"{spellsfound} Message: {spellmessage}", OutputType.Spells);
                logEvents.Handle(new SpellCastOnOtherEvent
                {
                    Spells = foundspells,
                    TargetName = targetname,
                    TimeStamp = timestamp,
                    Line = message,
                    LineCounter = lineCounter,
                    IsTest = isTest
                });
                return true;
            }

            return false;
        }
    }
}
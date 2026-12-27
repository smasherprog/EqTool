using EQTool.Models;
using System;
using System.Linq;

namespace EQTool.Services.Parsing
{
    public class ResistParser : IEqLogParser
    {
        private readonly EQSpells spells;
        private readonly LogEvents logEvents;
        private readonly SpellDurations spellDurations;

        public ResistParser(SpellDurations spellDurations, EQSpells spells, LogEvents logEvents)
        {
            this.spellDurations = spellDurations;
            this.spells = spells;
            this.logEvents = logEvents;
        }


        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            var m = ParseNPCSpell(line, timestamp, lineCounter, isTest);
            if (m != null)
            {
                logEvents.Handle(m);
                return true;
            }
            return false;
        }

        public ResistSpellEvent ParseNPCSpell(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            var resistmessage = line.StartsWith("You resist the ");
            if (resistmessage)
            {
                var spellname = line.Replace("You resist the ", string.Empty).Replace(" spell!", string.Empty).Trim();
                if (spells.AllSpells.TryGetValue(spellname, out var spell))
                {
                    if (spellDurations.IsDragonRoarSpell(spell))
                    {
                        logEvents.Handle(new DragonRoarEvent
                        {
                            Spell = spell,
                            TimeStamp = timestamp,
                            Line = line,
                            LineCounter = lineCounter,
                            IsTest = isTest
                        });
                    }

                    return new ResistSpellEvent { Spell = spell, isYou = true, TimeStamp = timestamp, Line = line, LineCounter = lineCounter, IsTest = isTest };
                }
            }

            resistmessage = line.StartsWith("Your target resisted the ");
            if (resistmessage)
            {
                var spellname = line.Replace("Your target resisted the ", string.Empty).Replace(" spell.", string.Empty).Trim();
                if (spells.AllSpells.TryGetValue(spellname, out var spell))
                {
                    return new ResistSpellEvent { Spell = spell, isYou = false, TimeStamp = timestamp, Line = line, LineCounter = lineCounter, IsTest = isTest };
                }
            }

            return null;
        }
    }
}

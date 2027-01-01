using EQTool.Models;
using System;
using System.Linq;

namespace EQTool.Services.Parsing
{
    public class ResistParser : IEqLogParser
    {
        private readonly EQSpells spells;
        private readonly LogEvents logEvents;

        public ResistParser(EQSpells spells, LogEvents logEvents)
        {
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

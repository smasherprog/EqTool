using EQTool.Models;
using System;
using System.Linq;

namespace EQTool.Services.Parsing
{
    public class YouForgetParser : IEqLogParser
    {
        public const string youForget = "You forget ";
        
        private readonly LogEvents logEvents;
        private readonly EQSpells spells;

        public YouForgetParser(LogEvents logEvents, EQSpells spells)
        {
            this.spells = spells;
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            if (!line.StartsWith(youForget))
                return false;

            var spell = line.Replace(youForget, string.Empty).Trim(' ', '.');
            logEvents.Handle(new YouForgetEvent { SpellName = spell, Line = line, TimeStamp = timestamp, LineCounter = lineCounter, IsTest = isTest });
            
            if (spells.AllSpells.TryGetValue(spell, out var foundSpell) && foundSpell.Classes.Count == 1)
            {
                logEvents.Handle(new ClassDetectedEvent { TimeStamp = timestamp, LineCounter = lineCounter, Line = line, PlayerClass = foundSpell.Classes.FirstOrDefault().Key, IsTest = isTest });
                logEvents.Handle(new PlayerLevelDetectionEvent { TimeStamp = timestamp, LineCounter = lineCounter, Line = line, PlayerLevel = foundSpell.Classes.FirstOrDefault().Value, IsTest = isTest });
            }

            return true;
        }
    }
}

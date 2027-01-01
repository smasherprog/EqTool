using EQTool.Models;
using System;
using System.Text.RegularExpressions;

namespace EQTool.Services.Parsing
{
    public class SpellWornOffOtherParser : IEqLogParser
    {
        //https://regex101.com/r/5u7bs7/1
        private const string wornOffPattern = @"^Your (?<spell_name>.+) spell has worn off\.";
        private readonly Regex wornOffRegex = new Regex(wornOffPattern, RegexOptions.Compiled);

        private readonly LogEvents logEvents;

        public SpellWornOffOtherParser(LogEvents logEvents)
        {
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            var e = MatchWornOffOther(line, timestamp, lineCounter, isTest);
            if (e != null)
            {
                logEvents.Handle(e);
                return true;
            }
            return false;
        }

        public SpellWornOffOtherEvent MatchWornOffOther(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            // return value
            SpellWornOffOtherEvent rv = null;

            var match = wornOffRegex.Match(line);
            if (match.Success)
            {
                // return an Event of the correct benefit_detriment
                rv = new SpellWornOffOtherEvent
                {
                    TimeStamp = timestamp,
                    Line = line,
                    LineCounter = lineCounter,
                    IsTest = isTest,
                    SpellName = match.Groups["spell_name"].Value
                };
            }

            return rv;
        }
    }
}

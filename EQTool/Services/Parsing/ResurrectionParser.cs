using EQTool.Models;
using System;

namespace EQTool.Services.Parsing
{
    public class ResurrectionParser : IEqLogParser
    {
        //[Sat Dec 19 21:14:03 2026] You regain some experience from resurrection.
        private const string RegainExperience = "You regain some experience from resurrection";

        private readonly LogEvents logEvents;

        public ResurrectionParser(LogEvents logEvents)
        {
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            var e = Match(line, timestamp, lineCounter, isTest);
            if (e != null)
            {
                logEvents.Handle(e);
                return true;
            }
            return false;
        }

        public YouResurrectedEvent Match(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            return line.StartsWith(RegainExperience, StringComparison.Ordinal)
                ? new YouResurrectedEvent { TimeStamp = timestamp, Line = line, LineCounter = lineCounter, IsTest = isTest }
                : null;
        }
    }
}

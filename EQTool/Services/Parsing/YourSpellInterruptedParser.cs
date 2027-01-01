using EQTool.Models;
using System;

namespace EQTool.Services.Parsing
{
    public class YourSpellInterruptedParser : IEqLogParser
    {
        public const string YouSpellisInterrupted = "Your spell is interrupted.";
        private readonly LogEvents logEvents;

        public YourSpellInterruptedParser(LogEvents logEvents)
        {
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            if (line == YouSpellisInterrupted)
            {
                logEvents.Handle(new YourSpellInterruptedEvent { Line = line, TimeStamp = timestamp, LineCounter = lineCounter, IsTest = isTest });
                return true;
            }
            return false;
        }
    }
}

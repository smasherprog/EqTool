using EQTool.Models;
using System;

namespace EQTool.Services.Parsing
{
    public class WelcomeParser : IEqLogParser
    {
        private readonly LogEvents logEvents;

        public WelcomeParser(LogEvents logEvents)
        {
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            bool rv = false;

            WelcomeEvent welcomeEvent = Match(line, timestamp, lineCounter, isTest);
            if (welcomeEvent != null)
            {
                logEvents.Handle(welcomeEvent);
                rv = true;
            }

            return rv;
        }

        public WelcomeEvent Match(string line, DateTime timestamp, int lineCounter, bool isTest)
        {
            WelcomeEvent rv = null;
            if (line == "Welcome to EverQuest!")
            {
                rv = new WelcomeEvent
                {
                    Line = line,
                    TimeStamp = timestamp,
                    LineCounter = lineCounter,
                    IsTest = isTest,
                };
            }
            return rv;
        }


    }
}

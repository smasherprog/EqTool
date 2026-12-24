using EQTool.Models;
using System;
using System.Text.RegularExpressions;

namespace EQTool.Services.Parsing
{
    // "<npc> engages <player>!" or, with the guild the log line now carries,
    // "<npc> engages <player> of <Guild Name>!".
    public class FTEParser : IEqLogParser
    {
        private const string EngagesString = " engages ";

        // The npc is matched lazily so it ends at the first " engages "; the player is a single
        // token, and the optional guild is everything inside the angle brackets.
        private static readonly Regex FTERegex = new Regex(
            @"^(?<npc>.+?) engages (?<player>[^\s<>!]+)(?: of <(?<guild>[^<>]+)>)?!$",
            RegexOptions.Compiled);

        private readonly LogEvents logEvents;

        public FTEParser(LogEvents logEvents)
        {
            this.logEvents = logEvents;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter)
        {
            var m = Parse(line, timestamp, lineCounter);
            if (m != null)
            {
                logEvents.Handle(m);
                return true;
            }
            return false;
        }

        public FTEEvent Parse(string line, DateTime timestamp, int lineCounter)
        {
            // Cheap checks first: this runs on every log line.
            if (!line.EndsWith("!") || line.IndexOf(EngagesString, StringComparison.Ordinal) == -1)
            {
                return null;
            }

            var match = FTERegex.Match(line);
            if (!match.Success)
            {
                return null;
            }

            var guild = match.Groups["guild"];
            return new FTEEvent
            {
                FTEPerson = match.Groups["player"].Value,
                NPCName = match.Groups["npc"].Value.Trim(),
                GuildName = guild.Success ? guild.Value.Trim() : null,
                TimeStamp = timestamp,
                LineCounter = lineCounter,
                Line = line
            };
        }
    }
}

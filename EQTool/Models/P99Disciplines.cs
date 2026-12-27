using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EQTool.Models
{
    // The disciplines on P99 (classic through Velious), per the class pages and the Disciplines page
    // on p99.funcamp.net. Disciplines are spells in spells_us.txt, which gives each one's class
    // levels and base reuse (recast) time; both match funcamp for every P99 discipline. Kept here is
    // what the spell file can't give: which disciplines P99 has (the file also has later ones) and
    // their exact P99 durations (the file only has whole 6-second ticks, and some of its entries
    // predate the January 2001 duration increases P99 uses).
    public static class P99Disciplines
    {
        public const int MaxLevel = 60;

        // A discipline's reuse timer drops a minute for each level gained after it is obtained, but
        // not below this: Stonestance and Thunderkick both bottom out at 4 minutes.
        public static readonly TimeSpan MinimumReuse = TimeSpan.FromMinutes(4);

        // Spell name -> P99 duration. Null means the spell file's duration is used: Unholy Aura lasts
        // until the next Harm Touch. Names are the spell file's ("Innerflame", "Fellstrike").
        private static readonly Dictionary<string, TimeSpan?> Durations = new Dictionary<string, TimeSpan?>(StringComparer.OrdinalIgnoreCase)
        {
            // every melee and hybrid class
            ["Resistant Discipline"] = TimeSpan.FromMinutes(5),
            ["Fearless Discipline"] = TimeSpan.FromSeconds(12),

            // Warrior
            ["Evasive Discipline"] = TimeSpan.FromMinutes(3),
            ["Charge Discipline"] = TimeSpan.FromSeconds(14),
            ["Mighty Strike Discipline"] = TimeSpan.FromSeconds(10),
            ["Defensive Discipline"] = TimeSpan.FromMinutes(3),
            ["Furious Discipline"] = TimeSpan.FromSeconds(9),
            ["Precision Discipline"] = TimeSpan.FromMinutes(3),
            ["Fellstrike Discipline"] = TimeSpan.FromSeconds(12),
            ["Fortitude Discipline"] = TimeSpan.FromSeconds(8),
            ["Aggressive Discipline"] = TimeSpan.FromMinutes(3),

            // Monk. Thunderkick, Silentfist and Ashenhand last until the next Flying Kick, Dragon
            // Punch or Eagle Strike, at most 3 minutes.
            ["Stonestance Discipline"] = TimeSpan.FromSeconds(12),
            ["Thunderkick Discipline"] = TimeSpan.FromMinutes(3),
            ["Whirlwind Discipline"] = TimeSpan.FromSeconds(9),
            ["Voiddance Discipline"] = TimeSpan.FromSeconds(8),
            ["Innerflame Discipline"] = TimeSpan.FromSeconds(12),
            ["Hundred Fists Discipline"] = TimeSpan.FromSeconds(15),
            ["Silentfist Discipline"] = TimeSpan.FromMinutes(3),
            ["Ashenhand Discipline"] = TimeSpan.FromMinutes(3),

            // Rogue
            ["Counterattack Discipline"] = TimeSpan.FromSeconds(9),
            ["Deadeye Discipline"] = TimeSpan.FromSeconds(18),
            ["Nimble Discipline"] = TimeSpan.FromSeconds(12),
            ["Kinesthetics Discipline"] = TimeSpan.FromSeconds(18),
            ["Blinding Speed Discipline"] = TimeSpan.FromSeconds(18),
            ["Duelist Discipline"] = TimeSpan.FromSeconds(12),

            // Paladin
            ["Holyforge Discipline"] = TimeSpan.FromMinutes(5),
            ["Sanctification Discipline"] = TimeSpan.FromSeconds(15),

            // Shadow Knight
            ["Unholy Aura Discipline"] = null,
            ["Leechcurse Discipline"] = TimeSpan.FromSeconds(20),

            // Ranger
            ["Trueshot Discipline"] = TimeSpan.FromMinutes(2),
            ["Weapon Shield Discipline"] = TimeSpan.FromSeconds(20),

            // Bard
            ["Deftdance Discipline"] = TimeSpan.FromSeconds(15),
            ["Puretone Discipline"] = TimeSpan.FromMinutes(4),
        };

        private const string CooldownSuffix = " Cooldown";

        // Whether a timer row's name is a discipline's cooldown, e.g. "Evasive Discipline Cooldown"
        public static bool IsCooldownName(string rowName)
        {
            return rowName != null && rowName.EndsWith(CooldownSuffix) &&
                IsDiscipline(rowName.Substring(0, rowName.Length - CooldownSuffix.Length));
        }

        public static bool IsDiscipline(string spellName)
        {
            return !string.IsNullOrEmpty(spellName) && Durations.ContainsKey(spellName);
        }

        // The P99 duration, or null when the spell file's duration applies.
        public static TimeSpan? Duration(string spellName)
        {
            return !string.IsNullOrEmpty(spellName) && Durations.TryGetValue(spellName, out var duration) ? duration : null;
        }

        // The level each class gets this discipline at, from every spell file entry by that name
        // (the first entry for some disciplines carries no class levels). Only P99-era levels count.
        public static Dictionary<PlayerClasses, int> Levels(EQSpells spells, string spellName)
        {
            var levels = new Dictionary<PlayerClasses, int>();
            if (!IsDiscipline(spellName) || !spells.YouCastSpells.TryGetValue(spellName, out var entries))
            {
                return levels;
            }
            foreach (var classLevel in entries.SelectMany(a => a.Classes))
            {
                if (classLevel.Value > 0 && classLevel.Value <= MaxLevel &&
                    (!levels.TryGetValue(classLevel.Key, out var existing) || classLevel.Value < existing))
                {
                    levels[classLevel.Key] = classLevel.Value;
                }
            }
            return levels;
        }

        // The level a player of this class gets the discipline at. For an unknown class (or one that
        // doesn't get it), the lowest level any class gets it, which still bounds the player's level.
        public static int? LevelObtained(Dictionary<PlayerClasses, int> levels, PlayerClasses? playerClass)
        {
            if (playerClass.HasValue && levels.TryGetValue(playerClass.Value, out var level))
            {
                return level;
            }
            return levels.Count > 0 ? levels.Values.Min() : (int?)null;
        }

        // The reuse time at this level: the spell's recast less a minute for each level gained after
        // the one the discipline is obtained at, down to MinimumReuse.
        public static TimeSpan Reuse(Spell spell, int levelObtained, int playerLevel)
        {
            var baseReuse = TimeSpan.FromMilliseconds(spell.recastTime);
            var levelsGained = Math.Max(0, Math.Min(playerLevel, MaxLevel) - levelObtained);
            var reuse = baseReuse - TimeSpan.FromMinutes(levelsGained);
            var floor = baseReuse < MinimumReuse ? baseReuse : MinimumReuse;
            return reuse < floor ? floor : reuse;
        }
    }
}

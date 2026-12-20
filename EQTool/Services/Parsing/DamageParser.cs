using EQTool.Models;
using EQTool.ViewModels;
using EQTool.ViewModels.MobInfoComponents;
using EQToolShared;
using EQToolShared.Enums;
using System;
using System.Text.RegularExpressions;

namespace EQTool.Services.Parsing
{
    public class DamageParser : IEqLogParser
    {
        private readonly ActivePlayer activePlayer;
        private readonly LogEvents logEvents;

        //https://regex101.com/r/JPpEcr/1
        private const string youHitPattern = @"^You (?<dmg_type>hit|slash|pierce|crush|claw|bite|sting|maul|gore|punch|kick|backstab|bash|slice|strike) (?<target_name>[\w` ]+) for (?<damage>[\d]+) point(s)? of damage";

        //https://regex101.com/r/nvSnKN/1        
        private const string youMissPattern = @"^You try to (?<dmg_type>hit|slash|pierce|crush|claw|bite|sting|maul|gore|punch|kick|backstab|bash|slice|strike) (?<target_name>[\w` ]+), but";

        //https://regex101.com/r/PJfNGm/1        
        private const string otherHitPattern = @"^(?<attacker_name>[\w`'\-. ]+?) (?<dmg_type>hits|slashes|pierces|crushes|claws|bites|stings|mauls|gores|punches|kicks|backstabs|bashes|slices|strikes) (?<target_name>[\w` ]+) for (?<damage>[\d]+) point(s)? of damage";

        //https://regex101.com/r/5oJEoN/1
        private const string othersMissPattern = @"^(?<attacker_name>[\w` ]+?) tries to (?<dmg_type>hit|slash|pierce|crush|claw|bite|sting|maul|gore|punch|kick|backstab|bash|slice|strike) (?<target_name>[\w` ]+), but";

        private const string nonMeleePattern = @"^(?<target_name>[\w` ]+) was hit by non-melee for (?<damage>[\d]+) point(s)? of damage";

        private readonly Regex youHitRegex = new Regex(youHitPattern, RegexOptions.Compiled);
        private readonly Regex youMissRegex = new Regex(youMissPattern, RegexOptions.Compiled);
        private readonly Regex otherHitRegex = new Regex(otherHitPattern, RegexOptions.Compiled);
        private readonly Regex othersMissRegex = new Regex(othersMissPattern, RegexOptions.Compiled);
        private readonly Regex nonMeleeRegex = new Regex(nonMeleePattern, RegexOptions.Compiled);

        // A ranger's double-damage bow shot logs three lines in one go:
        //   Your bow shot did double dmg.
        //   Sontalak was hit by non-melee for 48 points of damage.
        //   You hit Sontalak for 48 points of damage.
        // The non-melee line repeats the hit; count only the "You hit" line.
        private const string bowDoubleDamageMessage = "Your bow shot did double dmg.";
        private const double bowDoubleDamageWindowSeconds = 1;
        private DateTime? pendingBowDoubleDamage;

        // When your pet's lifetap procs, your log shows its damage as non-melee, as if you did it:
        //   Vobeker beams a smile at an ancient shard wyvern
        //   Vobeker says 'Ahhh, I feel much better now...'
        //   an ancient shard wyvern was hit by non-melee for 48 points of damage.
        // Credit that non-melee line to the pet. A player's own lifetap proc logs the same
        // emote under the player's name, and other people's pets emote too, so only the
        // pet we know is yours counts.
        private const string petLifetapPattern = @"^(?<pet_name>[\w` ]+) beams a smile at (?<target_name>[\w` ]+)$";
        private readonly Regex petLifetapRegex = new Regex(petLifetapPattern, RegexOptions.Compiled);
        private const int petProcWindowLines = 3;
        private const double petProcWindowSeconds = 1;
        private PendingPetProc pendingPetProc;

        private class PendingPetProc
        {
            public string PetName;
            public string TargetName;
            public DateTime TimeStamp;
            public int LineCounter;
        }

        // Damage shields. Yours and your pet's both show in your log as non-melee damage, right
        // after the shield's emote, and the line after that names who the mob attacked:
        //   Dopple Pop was burned.
        //   Dopple Pop was hit by non-melee for 25 points of damage.
        //   Dopple Pop hits Jarobn for 74 points of damage.        <- your pet: the pet's shield
        // Other people's shields show only the emote, with no non-melee line. So the non-melee
        // event is held for one line until we know whose shield it was.
        private const string damageShieldPattern = @"^(?<target_name>[\w` ]+) (was burned|was pierced by thorns|was tormented)\.$";
        private readonly Regex damageShieldRegex = new Regex(damageShieldPattern, RegexOptions.Compiled);
        private string lastDamageShieldTarget;
        private int lastDamageShieldLine = -1;
        private DamageEvent heldDamageShieldHit;

        private readonly PetViewModel playerPet;

        public DamageParser(ActivePlayer activePlayer, LogEvents logEvents, PetViewModel playerPet)
        {
            this.activePlayer = activePlayer;
            this.logEvents = logEvents;
            this.playerPet = playerPet;
        }

        private string TakePetProcAttacker(string targetName, DateTime timestamp, int lineCounter)
        {
            var pending = pendingPetProc;
            if (pending == null)
            {
                return null;
            }

            if (lineCounter - pending.LineCounter > petProcWindowLines || Math.Abs((timestamp - pending.TimeStamp).TotalSeconds) > petProcWindowSeconds)
            {
                pendingPetProc = null;
                return null;
            }

            if (!string.Equals(pending.TargetName, targetName, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            pendingPetProc = null;
            return pending.PetName;
        }

        public bool Handle(string line, DateTime timestamp, int lineCounter)
        {
            if (heldDamageShieldHit != null)
            {
                var held = heldDamageShieldHit;
                heldDamageShieldHit = null;
                held.AttackerName = DamageShieldOwner(held.TargetName, line);
                logEvents.Handle(held);
            }

            var de = Match(line, timestamp, lineCounter);
            if (de != null)
            {
                de.LineCounter = lineCounter;
                de.Line = line;
                de.TimeStamp = timestamp;
                if (IsDamageShieldHit(de, lineCounter))
                {
                    heldDamageShieldHit = de;
                    return true;
                }
                logEvents.Handle(de);
                return true;
            }
            return false;
        }

        private bool IsDamageShieldHit(DamageEvent de, int lineCounter)
        {
            return de.DamageType == "non-melee" &&
                de.AttackerName == "You" &&
                lastDamageShieldLine == lineCounter - 1 &&
                string.Equals(lastDamageShieldTarget, de.TargetName, StringComparison.OrdinalIgnoreCase);
        }

        // Your own shield's hit is always followed by the mob's attack on YOU, or by your kill.
        // When your pet tanks out of view, your log shows its shield but not the mob's swings at it,
        // so a shield hit not followed by an attack on you is your pet's.
        private string DamageShieldOwner(string mobName, string nextLine)
        {
            var petName = playerPet.IsPetNameKnown ? playerPet.PetName : null;

            var attack = otherHitRegex.Match(nextLine);
            if (!attack.Success)
            {
                attack = othersMissRegex.Match(nextLine);
            }
            if (attack.Success && string.Equals(attack.Groups["attacker_name"].Value, mobName, StringComparison.OrdinalIgnoreCase))
            {
                return petName != null && attack.Groups["target_name"].Value == petName ? petName : "You";
            }

            // the mob attacking you with a verb the regexes above do not know
            if (nextLine.StartsWith(mobName + " ", StringComparison.OrdinalIgnoreCase) && nextLine.Contains(" YOU"))
            {
                return "You";
            }

            if (nextLine.StartsWith("You have slain ", StringComparison.Ordinal))
            {
                return "You";
            }

            if (petName != null && nextLine.EndsWith(" has been slain by " + petName + "!", StringComparison.Ordinal))
            {
                return petName;
            }

            return petName ?? "You";
        }

        private void GuessLevelFromHit(DamageEvent damageEvent)
        {
            if (damageEvent.DamageDone <= 0 ||
                string.IsNullOrWhiteSpace(damageEvent.AttackerName) ||
                string.Equals("you", damageEvent.AttackerName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals("kick", damageEvent.DamageType, StringComparison.OrdinalIgnoreCase) ||
                string.Equals("backstab", damageEvent.DamageType, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var added = 0;
            if (damageEvent.AttackerName.IndexOf("giant", StringComparison.OrdinalIgnoreCase) != -1 || damageEvent.AttackerName.IndexOf("spectre", StringComparison.OrdinalIgnoreCase) != -1)
            {
                added = 20;
            }

            if (MasterNPCList.NPCs.Contains(damageEvent.AttackerName))
            {
                if (damageEvent.DamageDone <= 60)
                {
                    damageEvent.LevelGuess = (int?)(damageEvent.DamageDone / 2f);
                }
                else
                {
                    damageEvent.LevelGuess = (int?)(((damageEvent.DamageDone - added - 60f) / 4f) + 30f);
                }
            };
        }

        public DamageEvent Match(string line, DateTime timestamp, int lineCounter)
        {
            if (line == bowDoubleDamageMessage)
            {
                pendingBowDoubleDamage = timestamp;
                return null;
            }

            // returns null so other parsers still see the emote
            var damageShield = damageShieldRegex.Match(line);
            if (damageShield.Success)
            {
                lastDamageShieldTarget = damageShield.Groups["target_name"].Value;
                lastDamageShieldLine = lineCounter;
                return null;
            }

            // returns null so PetParser still sees the emote
            var lifetap = petLifetapRegex.Match(line);
            if (lifetap.Success)
            {
                var petName = lifetap.Groups["pet_name"].Value;
                if (playerPet.IsPetNameKnown && petName == playerPet.PetName)
                {
                    pendingPetProc = new PendingPetProc
                    {
                        PetName = petName,
                        TargetName = lifetap.Groups["target_name"].Value,
                        TimeStamp = timestamp,
                        LineCounter = lineCounter
                    };
                }
                return null;
            }

            // you hit
            var match = youHitRegex.Match(line);
            if (match.Success)
            {
                var rv = new DamageEvent
                {
                    Line = line,
                    LineCounter = lineCounter,
                    TimeStamp = timestamp,
                    TargetName = match.Groups["target_name"].Value,
                    AttackerName = "You",
                    DamageDone = int.Parse(match.Groups["damage"].Value),
                    DamageType = match.Groups["dmg_type"].Value,
                    LevelGuess = null
                };
                GuessLevelFromHit(rv);
                // if we see a backstab from current player, set current player class to rogue
                if (rv.AttackerName == "You" && activePlayer.Player?.PlayerClass != PlayerClasses.Rogue)
                {
                    if (rv.DamageType == "backstab")
                    {
                        logEvents.Handle(new ClassDetectedEvent { TimeStamp = timestamp, Line = line, PlayerClass = PlayerClasses.Rogue });
                    }
                }

                return rv;
            }

            // you miss
            match = youMissRegex.Match(line);
            if (match.Success)
            {
                return new DamageEvent
                {
                    Line = line,
                    LineCounter = lineCounter,
                    TimeStamp = timestamp,
                    TargetName = match.Groups["target_name"].Value,
                    LevelGuess = null,
                    AttackerName = "You",
                    DamageDone = 0,
                    DamageType = match.Groups["dmg_type"].Value
                };
            }

            // others hit
            match = otherHitRegex.Match(line);
            if (match.Success)
            {
                var r = new DamageEvent
                {
                    Line = line,
                    LineCounter = lineCounter,
                    TimeStamp = timestamp,
                    TargetName = match.Groups["target_name"].Value,
                    AttackerName = match.Groups["attacker_name"].Value,
                    DamageDone = int.Parse(match.Groups["damage"].Value),
                    DamageType = match.Groups["dmg_type"].Value
                };
                GuessLevelFromHit(r);
                return r;
            }

            // others miss
            match = othersMissRegex.Match(line);
            if (match.Success)
            {
                var r = new DamageEvent
                {
                    Line = line,
                    LineCounter = lineCounter,
                    TimeStamp = timestamp,
                    TargetName = match.Groups["target_name"].Value,
                    AttackerName = match.Groups["attacker_name"].Value,
                    DamageDone = 0,
                    DamageType = match.Groups["dmg_type"].Value
                };
                GuessLevelFromHit(r);
                return r;
            }

            // non-melee damage (direct damage spell, or dmg shield, or weapon proc)
            match = nonMeleeRegex.Match(line);
            if (match.Success)
            {
                if (pendingBowDoubleDamage.HasValue)
                {
                    var bowShotTime = pendingBowDoubleDamage.Value;
                    pendingBowDoubleDamage = null;
                    if (Math.Abs((timestamp - bowShotTime).TotalSeconds) <= bowDoubleDamageWindowSeconds)
                    {
                        return null;
                    }
                }

                var targetName = match.Groups["target_name"].Value;
                var r = new DamageEvent
                {
                    Line = line,
                    LineCounter = lineCounter,
                    TimeStamp = timestamp,
                    TargetName = targetName,
                    AttackerName = TakePetProcAttacker(targetName, timestamp, lineCounter) ?? "You",
                    DamageDone = int.Parse(match.Groups["damage"].Value),
                    DamageType = "non-melee",
                    LevelGuess = null
                };
                //r.LevelGuess = GuessLevelFromHit(r.DamageDone, r.AttackerName);
                return r;
            }
            return null;
        }

        public enum PetLevel
        {
            Best,
            AboveAverage,
            Average,
            BelowAverage,
            Worst
        }

        public static PetLevel GetPetLevel(int hit, PlayerClasses playerClasses, int playerlevel)
        {
            if (playerClasses == PlayerClasses.Magician)
            {
                switch (hit)
                {
                    case 12 when playerlevel <= 4:
                    case 16 when playerlevel <= 8:
                    case 18 when playerlevel <= 12:
                    case 20 when playerlevel <= 16:
                    case 22 when playerlevel <= 20:
                    case 26 when playerlevel <= 24:
                    case 28 when playerlevel <= 29:
                    case 34 when playerlevel <= 34:
                    case 40 when playerlevel <= 39:
                    case 48 when playerlevel <= 44:
                    case 56 when playerlevel <= 49:
                    case 58 when playerlevel <= 51:
                    case 60 when playerlevel <= 57:
                        return PetLevel.Best;
                    case 11:
                        return PetLevel.AboveAverage;
                    case 10:
                        return PetLevel.Average;
                    case 9:
                        return PetLevel.BelowAverage;
                    case 8:
                        return PetLevel.Worst;
                }
            }

            return PetLevel.AboveAverage;
        }
    }
}

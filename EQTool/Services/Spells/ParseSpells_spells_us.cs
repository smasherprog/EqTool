using EQTool.Models;
using EQTool.ViewModels;
using EQToolShared.Enums;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using EQToolShared.Extensions;

namespace EQTool.Services
{
    public class ParseSpells_spells_us
    {
        private List<SpellBase> _Spells = new List<SpellBase>();
        private readonly EQToolSettings settings;
        private readonly LoggingService loggingService;
        private readonly ActivePlayer activePlayer;

        public ParseSpells_spells_us(EQToolSettings settings, LoggingService loggingService, ActivePlayer activePlayer)
        {
            this.settings = settings;
            this.loggingService = loggingService;
            this.activePlayer = activePlayer;
        }

        private readonly HashSet<string> IgnoreSpells = new HashSet<string>()
        {
            "Shield of the Ring",
            "FireElementalAttack2",
            "Outbreak",
            "Paroxysm of Zek",
            "Dark Madness",
            "Peace of the Disciple Strike",
            "HandOfHolyVengeanceIRecourse",
            "HandOfHolyVengeanceIIRecourse",
            "HandOfHolyVengeanceIVRecourse",
            "HandOfHolyVengeanceVRecourse",
            "HandOfHolyVengeanceIRecourse",
            "Complete Heal",
            "Denon`s Disruptive Discord",
            "Chords of Dissonance",
            "Infection Test 1",
            "Infection Test 2",
            "Levitate Test",
            "Test GLT",
            "Test GMD",
            "Test Shield",
            "Test GACD",
            "Bond of Sathir",
            "Soul Consumption R.",
            "Soul Claw Strike",
            "Malevolent Vex",
            "Caustic Mist",
            "Ojun Roar",
            "Dragon Bellow",
            "Ice Comet",
            "IceBoneFrostBurst",
            "FrostAOE",
            "Ring of Winter",
            "Frost Shards",
            "Umbral Rot",
            "Grimling Rot",
            "Crystal Roar",
            "Rimebone Frost Burst",
            "Trushar's Frost",
            "Icicle Shock",
            "Shock of Frost",
            "Talendor's Immolating Breath",
            "Lava Breath - Test",
            "Vengeance of the Undying",
            "Gift of A'err",
            "Zun`Muram's Terror",
            "Extended Regeneration",
            "Aura of Battle",
            "Nature's Recovery",
            "Regrowth of Dar Khura",
            "Vampyre Regeneration",
            "Aura of Courage",
            "Aura of Daring",
            "Aura of Bravery",
            "Aura of Valor",
            "Aura of Resolution",
            "Refreshment"
        };
        private readonly List<int> IgnoreIds = new List<int>()
        {
            6615
        };

        private readonly List<string> IgnoreRomanNumerals = new List<string>()
        {
            " I",
            " II",
            " III",
            " IV",
           " V",
           " VI",
           " VII",
           " VIII",
           " IX",
           " X",
            " X",
            " XI",
            " XII",
            " XIII",
            " XIV"
        };
        private readonly List<string> GoodRomanNumeralSpells = new List<string>()
        {
            "Cannibalize",
            "Rune",
            "Yaulp",
            "Burnout",
            "Contact Poison",
            "Berserker Madness",
            "Brittle Haste",
            "Feeble Mind",
            "Injected Poison",
            "Clarity",
            "Monster Summoning",
            "Dizzy",
            "Berserker Madness",
            "Blinding Poison",
            "Feeble Mind"
        };

        private readonly List<string> SpellCastableByEveryone = new List<string>()
        {
            "Aura of Blue Petals",
            "Aura of White Petals",
            "Aura of Red Petals",
            "Aura of Black Petals",
            "Shield of the Eighth",
            "Frostreaver's Blessing",
        };

        public class EpicSpellTime
        {
            public PlayerClasses PlayerClass { get; set; }
            public int CastTime { get; set; }
        }

        public static readonly Dictionary<string, EpicSpellTime> EpicSpells = new Dictionary<string, EpicSpellTime>
        {
            { "Wrath of Nature", new EpicSpellTime{ CastTime = 9000, PlayerClass= PlayerClasses.Druid } },
            { "Speed of the Shissar", new EpicSpellTime{ CastTime = 6000, PlayerClass= PlayerClasses.Enchanter } },
            { "Torment of Shadows",new EpicSpellTime{ CastTime = 9000, PlayerClass=  PlayerClasses.Necromancer } },
            { "Earthcall", new EpicSpellTime{ CastTime = 0, PlayerClass= PlayerClasses.Ranger } },
            { "Soul Consumption",new EpicSpellTime{ CastTime = 0, PlayerClass=  PlayerClasses.ShadowKnight } },
            { "Curse of the Spirits", new EpicSpellTime{ CastTime = 9000, PlayerClass= PlayerClasses.Shaman } },
            { "Barrier of Force", new EpicSpellTime{ CastTime = 15000, PlayerClass= PlayerClasses.Wizard } },
            { "Dance of the Blade", new EpicSpellTime{ CastTime = 0, PlayerClass= PlayerClasses.Bard } },
            { "Celestial Tranquility", new EpicSpellTime{ CastTime = 0, PlayerClass= PlayerClasses.Monk } },
            { "Seething Fury", new EpicSpellTime{ CastTime = 0, PlayerClass= PlayerClasses.Rogue } },
            { "Manifest Elements", new EpicSpellTime{ CastTime = 0, PlayerClass= PlayerClasses.Magician } }
        };
        private readonly List<SpellType> IgnoreSpellTypes = new List<SpellType>()
        {
              SpellType.RagZhezumSpecial
        };


        public List<SpellBase> GetSpells(Servers servers)
        {
            if (_Spells.Any())
            {
                return _Spells;
            }
            var isdebug = false;
#if DEBUG && !TEST
            isdebug = true;
#endif 
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            var spells = new Dictionary<string, SpellBase>();
            var spellfile = "spells_us.txt";
            var spellsfile = new FileInfo(Paths.Combine(settings.DefaultEqDirectory, spellfile));
            if (spellsfile.Exists)
            {
                var spellCacheName = $"SpellCache{servers}_4";
                if (!isdebug)
                {
                    spellCacheName = new string(spellCacheName.Where(a => char.IsLetterOrDigit(a)).ToArray()) + ".json";
                    if (File.Exists(spellCacheName))
                    {
                        try
                        {
                            var spellFilePath = Paths.InExecutableDirectory(spellCacheName);
                            _Spells = CacheSerializer.ReadFromFile<List<SpellBase>>(spellFilePath);
                            stopwatch.Stop();
                            Debug.Write($"Took {stopwatch.ElapsedMilliseconds}ms to build spells");
                            return _Spells;
                        }
                        catch (Exception ex)
                        {
                            loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
                        }
                    }
                }
                
                var spellastext = File.ReadAllLines(Paths.Combine(settings.DefaultEqDirectory, spellfile));
                var desctypes = new List<DescrNumber>() {
                 DescrNumber.ThePlanes,
                 DescrNumber.Luclin,
                 DescrNumber.Taelosia,
                 DescrNumber.Discord
                };
                var ignorespelltypes = new List<SpellType>()
                {
                    SpellType.TargetedAreaofEffectLifeTap,
                    SpellType.AreaofEffectCaster,
                    SpellType.AreaPCOnly,
                    SpellType.AreaNPCOnly,
                    SpellType.AreaofEffectPCV2,
                    SpellType.RagZhezumSpecial,
                    SpellType.Corpse,
                    SpellType.TargetedAreaofEffectLifeTap,
                    SpellType.TargetedAreaofEffectLifeTap,
                };
                foreach (var item in spellastext)
                {
                    var spell = ParseP99Line(item);
                    if (spell == null || (string.IsNullOrWhiteSpace(spell.name) &&
                        string.IsNullOrWhiteSpace(spell.cast_on_you) &&
                        spell.buffduration <= 0 &&
                        spell.spell_icon <= 0
                        ))
                    {
                        continue;
                    }

                    if (IgnoreIds.Contains(spell.id) ||
                        ignorespelltypes.Contains(spell.SpellType) ||
                        spell.name.Contains("Translocate") ||
                        spell.name.Contains("Translocation") ||
                        spell.name.Contains("Prayer to ") ||
                        spell.name.Contains(" Port") ||
                        spell.name.Contains("Journey:") ||
                        spell.name.Contains("Ring of ") ||
                        spell.name.Contains("Portal")
                        )
                    {
                        continue;
                    }

                    // The log shows these with "..", which the cast-on-you parser trims to one period
                    // (Defensive's "You assume a defensive fighting style.." and Puretone's).
                    if (P99Disciplines.IsDiscipline(spell.name) && spell.cast_on_you.EndsWith(".."))
                    {
                        spell.cast_on_you = spell.cast_on_you.Substring(0, spell.cast_on_you.Length - 1);
                    }

                    if (spell.name.StartsWith("Primal Essence"))
                    {
                        if (!spell.Classes.ContainsKey(PlayerClasses.Shaman))
                        {
                            spell.Classes.Add(PlayerClasses.Shaman, 35);
                        }
                    }

                    if (spell.name == "Pacify")
                    {
                        spell.buffduration = 35;
                    }

                    if (spell.name == "Bind Sight")
                    {//spells file is not correct
                        spell.buffduration = 999;
                    }

                    if (spell.name == "Wake of Tranquility")
                    {
                        spell.buffduration = 1000;// any number to make the duration work correctly
                    }

                    if (spell.name == "Rampage")
                    {
                        spell.buffduration = 1000;// any number to make the duration work correctly
                    }

                    if (spell.name == "LowerElement")
                    {
                        if (!spell.Classes.ContainsKey(PlayerClasses.Wizard))
                        {
                            spell.Classes.Add(PlayerClasses.Wizard, 51);
                        }
                    }

                    if (spell.name == "Soul Well")
                    {
                        spell.casttime = 13 * 1000; 
                        if (!spell.Classes.ContainsKey(PlayerClasses.Necromancer))
                        {
                            spell.Classes.Add(PlayerClasses.Necromancer, 50);
                        }
                    }

                    if (spell.Classes.Any() && spell.Classes.All(a => a.Value > 60 && a.Value <= 255))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} Class Level Out of range");
                        continue;
                    }

                    if (spell.name.StartsWith("GM "))
                    {
                        // Debug.WriteLine($"Skipping {spell.name} GM");
                        continue;
                    }

                    if (spell.name.StartsWith("Guide "))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} Guide");
                        continue;
                    }

                    if (spell.name.StartsWith("NPC"))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} NPC");
                        continue;
                    }

                    if (spell.name.IndexOf("test", StringComparison.OrdinalIgnoreCase) != -1)
                    {
                        //Debug.WriteLine($"Skipping {spell.name} NPC");
                        continue;
                    }

                    if (spell.name.IndexOf("beta", StringComparison.OrdinalIgnoreCase) != -1)
                    {
                        //Debug.WriteLine($"Skipping {spell.name} NPC");
                        continue;
                    }

                    if (spell.resisttype > ResistType.DISEASE)
                    {
                        //Debug.WriteLine($"Skipping {spell.name} ResistType");
                        continue;
                    }

                    if (!spell.name.StartsWith("Alter Plane") && !spell.name.StartsWith("Primal Essence") && (desctypes.Contains(spell.DescrNumber) || spell.DescrNumber >= DescrNumber.Traps2))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} DescrNumber");
                        continue;
                    }

                    if (IgnoreSpells.Contains(spell.name))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} DescrNumber");
                        continue;
                    }

                    if (!GoodRomanNumeralSpells.Any(a => spell.name.StartsWith(a)) && IgnoreRomanNumerals.Any(a => spell.name.EndsWith(a)))
                    {
                        //Debug.WriteLine($"Skipping {spell.name} RomanNumerals");
                        continue;
                    }

                    if (IgnoreSpellTypes.Contains(spell.SpellType))
                    {
                        //Debug.WriteLine($"Skipping {spell.SpellType} {spell.name} IgnoreSpellTypes");
                        continue;
                    }

                    if (spell.name == "Levitate")
                    {
                        var peggylev = ParseP99Line(item);
                        peggylev.name = "Peggy Levitate";
                        peggylev.buffduration = 120;
                        peggylev.buffdurationformula = 12;
                        peggylev.casttime = 6000;
                        if (!spells.ContainsKey(peggylev.name))
                        {
                            spells.Add(peggylev.name, peggylev);
                        }
                    }

                    if (SpellCastableByEveryone.Contains(spell.name))
                    {
                        if (!spell.Classes.ContainsKey(PlayerClasses.Other))
                        {
                            spell.Classes.Add(PlayerClasses.Other, 46);
                        }
                    }

                    if (spell.name == "Maniacal Strength")
                    {
                        spell.name = "Manicial Strength";
                    }
                    
                    if (spell.name == "Lay on Hands")
                    {
                        spell.recastTime = 4320000; // 72 minutes in milliseconds
                    }

                    if (spells.TryGetValue(spell.name, out var spellinlist))
                    {
                        if (spellinlist.Classes.Any() && !spell.Classes.Any())
                        {
                            //Debug.WriteLine($"NOT updating Duplicate Spells {spell.name}");
                        }
                        else
                        {
                            //Debug.WriteLine($"Duplicate Spells Update {spell.name}");
                            //skippedcounter++;
                            spells[spell.name] = spell;
                        }
                    }
                    else
                    {
                        spells.Add(spell.name, spell);
                    }
                }
                // Debug.WriteLine($"Skipped {skippedcounter}");


                _Spells = spells.Values.ToList();
                stopwatch.Stop();
                Debug.Write($"Took {stopwatch.ElapsedMilliseconds}ms to build spells");
                try
                {
                    var filetodelete = Directory.GetFiles(Paths.ExecutableDirectory(), "*SpellCache*", SearchOption.TopDirectoryOnly).FirstOrDefault();
                    if (filetodelete != null)
                    {
                        File.Delete(filetodelete);
                    }
                }
                catch (Exception)
                {

                }
                try
                {
                    CacheSerializer.WriteToFile(Paths.InExecutableDirectory(spellCacheName), _Spells);
                }
                catch (Exception ex)
                {
                    loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
                }
            }

            return _Spells;
        }

        private static SpellBase ParseLine(string line, int offset, int spelliconoffset)
        {
            try
            {
                var splits = line.Split('^');
                var spellName = splits[1];
                var classes = new Dictionary<PlayerClasses, int>();
                for (var i = 104 - offset; i < 104 - offset + (int)PlayerClasses.Enchanter + 1; i++)
                {
                    if (int.TryParse(splits[i], out var l))
                    {
                        if (l >= 0 && l < 255)
                        {
                            var clas = (PlayerClasses)(i - 104 + offset);
                            classes.Add(clas, l);
                        }
                    }
                }
                var resisttype = (ResistType)Enum.Parse(typeof(ResistType), splits[85 - offset]);
                var descrtype = splits.Length >= 157 ? (DescrNumber)Enum.Parse(typeof(DescrNumber), splits[157 - offset]) : 0;
                var spelltype = (SpellType)Enum.Parse(typeof(SpellType), splits[98 - offset]);


                var id = int.Parse(splits[0]);
                var buffduration = int.Parse(splits[17]);
                var buffdurationformula = int.Parse(splits[16]);
                var pvp_buffdurationformula = (splits.Length >= 181) ? int.Parse(splits[181 - offset]) : 0;
                var benefit_detriment = int.Parse(splits[83 - offset]);
                var casttime = int.Parse(splits[13]);
                var cast_on_other = splits[7].Trim();
                var cast_on_you = splits[6].Trim();
                var spell_fades = splits[8].Trim();
                var spell_icon = int.Parse(splits[144 - spelliconoffset]);
                var ResistCheck = int.Parse(splits[147 - offset]);
                var recasttime = int.Parse(splits[15]);

                var petReagents = new List<Tuple<PetReagent, int>>();
                for (var ndx = 58; ndx <= 61; ndx++)
                {
                    // get the reagent ID (fields 58-61)and the associated quantity (fields 62-65)
                    if (Enum.TryParse<PetReagent>(splits[ndx], out var petReagent))
                    {
                        var quantity = int.Parse(splits[ndx + 4]);
                        if (petReagent != PetReagent.NotUsed)
                        {
                            petReagents.Add(new Tuple<PetReagent, int>(petReagent, quantity));
                        }
                    }
                }

                var ret = new SpellBase
                {
                    id = id,
                    name = spellName,
                    buffduration = buffduration,
                    buffdurationformula = buffdurationformula,
                    pvp_buffdurationformula = pvp_buffdurationformula,
                    benefit_detriment = (SpellBenefitDetriment)benefit_detriment,
                    cast_on_other = cast_on_other,
                    casttime = casttime,
                    cast_on_you = cast_on_you,
                    spell_fades = spell_fades,
                    Classes = classes,
                    spell_icon = spell_icon,
                    resisttype = resisttype,
                    ResistCheck = ResistCheck,
                    DescrNumber = descrtype,
                    SpellType = spelltype,
                    recastTime = recasttime,
                    PetReagents = petReagents
                };

                if (EpicSpells.TryGetValue(ret.name, out var foundepic))
                {
                    ret.casttime = foundepic.CastTime;
                    ret.Classes[foundepic.PlayerClass] = 46;
                }

                
                return ret;
            }
            catch (Exception e)
            {
                Debug.WriteLine(e.Message);
            }
            return null;
        }

        public static SpellBase ParseP99Line(string line)
        {
            return ParseLine(line, 0, 0);
        }
    }
}

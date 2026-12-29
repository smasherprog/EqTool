using System;
using System.Collections.Generic;
using System.Linq;

namespace EQToolShared
{
    public static class MasterItemList
    {
        public static HashSet<string> ItemsFastLoopup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static List<string> ItemsFastLoop = new List<string>();
        public static List<char> ValidChars = new List<char>();

        /// <summary>Items MasterItemList.txt cannot hold, because it separates names with commas.</summary>
        public static readonly string[] NamesWithComma =
        {
            "Talisen, Bow of the Trailblazer", "Blackstar, Mace of Night", "BladeStorm, Katana of Steel Sleet",
            "Blight, Hammer of the Scourge", "Dawncaller, Blade of the Morning", "DawnFire, Morning Star of Light",
            "Gaudralek, Sword of the Sky", "Meljeldin, Bane of Giants", "Monsoon, Sword of the Swiftwind",
            "Siren Song, Dagger of the Sea", "Soul Leech, Dark Sword of Blood", "Torn, burnt book",
            "Torn, Frost covered book", "Typhoon, Sword of the Tidalwave",
        };

        static MasterItemList()
        {
            var temp = Properties.Resources.MasterItemList.Split(',').Select(a => a.Trim()).Where(a => a.Length > 0).Concat(NamesWithComma);
            ItemsFastLoop = temp.Distinct().OrderBy(s => !char.IsDigit(s.FirstOrDefault())).ThenByDescending(a => a.Length).ToList();
            ItemsFastLoopup = new HashSet<string>(ItemsFastLoop, StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < ItemsFastLoop.Count; i++)
            {
                foreach (var c in ItemsFastLoop[i])
                {
                    if (c != ',' && !ValidChars.Contains(c))
                    {
                        ValidChars.Add(c);
                    }
                }
            }
        }
    }
}

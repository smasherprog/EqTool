using EQToolShared;
using System.Text.RegularExpressions;

namespace EQToolApis.Models
{
    public class EQItemImage
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ImageName { get; set; } = string.Empty;
    }

    public static class EQItemImageList
    {
        public static List<EQItemImage> Items { get; private set; } = [];

        /// <summary>
        /// The wiki's name for items that we spell with other capitals or without the apostrophe, by lower-case
        /// name: "scribbled note" is "Scribbled Note" there. Its page titles are case-sensitive.
        /// </summary>
        public static Dictionary<string, string> WikiNames { get; private set; } = [];

        public static void Load(string filePath)
        {
            var results = new List<EQItemImage>();
            foreach (var line in File.ReadLines(filePath))
            {
                var parts = line.Split('\t');
                if (parts.Length < 3)
                {
                    continue;
                }
                if (!int.TryParse(parts[0].Trim(), out var id))
                {
                    continue;
                }
                results.Add(new EQItemImage
                {
                    Id = id,
                    Name = parts[1].Trim(),
                    ImageName = parts[2].Trim()
                });
            }
            Items = results;

            var filenames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in results)
            {
                _ = filenames.TryAdd(SpellingKey(item.Name), item.Name);
            }
            var titles = WikiTitles.ToDictionary(SpellingKey, StringComparer.OrdinalIgnoreCase);
            var wikinames = new Dictionary<string, string>();
            foreach (var name in MasterItemList.ItemsFastLoop)
            {
                var key = SpellingKey(name);
                var wikiname = titles.TryGetValue(key, out var title) ? title
                    : filenames.TryGetValue(key, out var filename) ? WithOurQuotes(filename, name)
                    : name;
                if (wikiname != name)
                {
                    _ = wikinames.TryAdd(name.ToLowerInvariant(), wikiname);
                }
            }
            WikiNames = wikinames;
        }

        // Titles the icon file gets wrong or does not have. Found by comparing our item links with the links on
        // the wiki's zone pages.
        private static readonly string[] WikiTitles =
        [
            "100' of Waterproofed Rope", "A captured message", "A Dusty Sealed Canopic", "A Faded Salil's Writ Page",
            "A faded Velishoul's Tome Page", "A King Cod Card", "A Sealed Letter", "A 'Sparkle' Purse",
            "A Strategic Map of Kithicor", "A tattered note", "A Wooden Heart", "Abashi`s Rod of Disempowerment",
            "Akkirus` Mask of Warfare", "Blackbox A Series", "Breezeboot's Frigid Gnasher", "Camii`s Bracer of Vigor",
            "Chief Ry`Gorr's Head", "Chipped Cat's Eye Agate", "Crypt Master's Conjuring Stone",
            "Crystasia`s Crystal Ring", "Do`Vassir`s Gauntlets of Might", "Electrum-bladed Wakizashi",
            "Feeliux`s Cord of Velocity", "First Half of Al`Tarlkal's Tome", "First Half of Vin`Pekir's Tome",
            "Harnessed soul gem", "Hobart`s War Helmet", "Large Raw-hide Gloves", "Lath Drinor",
            "Maclaer`s Boots of Silence", "Markar's Discord", "Mrylokar`s Dagger of Vengeance", "Neh`Ashiir's Diary",
            "Ring of Di`zok", "Ro's Fiery Sundering", "Rowyl`s Metal Armguards", "Sal`Varae`s Robe of Darkness",
            "Scaled Curskin", "Second Half of Al`Tarlkal's Tome", "Second Half of Vin`Pekir's Tome", "Shackle key",
            "Sirran`s Boots of Insanity", "Skin like Rock", "Small Crafted Pauldron", "Solist`s Earring of Insight",
            "Ssra`s Bloodstone Eyepatch", "Swift Like the Wind", "Teir`Dal Sai", "Tiny Collar", "Tishan's Relocation",
            "Tolan`s Longsword of the Glade", "Torbas' Acid Blast", "Turgur's Insects",
            "Tvenken`s Slippers of Silence", "Uiliak`s Talisman", "Valtron`s Necklace of Wonder",
            "Viik`s Pauldrons of Pain", "Vyemm`s Fang", "Vyemm`s Left Eye", "Vyemm`s Right Eye",
            "Vyrinn`s Earring of Insanity", "Whirl Till You Hurl", "Windraider`s Belt", "Wolf-hide Sleeves",
            "Yakatizma`s Shield of Crafting",
        ];

        // Names that differ only in capitals, spacing or quotes are the same item.
        private static string SpellingKey(string name)
        {
            return Regex.Replace(name.Replace("Spell: ", string.Empty).Replace("'", string.Empty).Replace("`", string.Empty), @"\s+", " ").Trim();
        }

        // The file has a backtick for every apostrophe, so where our name has a quote, ours is the one to trust.
        private static string WithOurQuotes(string filename, string ours)
        {
            return filename.Length == ours.Length
                ? string.Concat(filename.Zip(ours, (a, b) => a == '`' && b is '`' or '\'' ? b : a == '`' ? '\'' : a))
                : filename.Replace('`', '\'');
        }
    }
}

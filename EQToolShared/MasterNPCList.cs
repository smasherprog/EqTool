using System;
using System.Collections.Generic;
using System.Linq;

namespace EQToolShared
{
    public static class MasterNPCList
    {
        public static HashSet<string> NPCs = new HashSet<string>();
        static MasterNPCList()
        {
            NPCs = new HashSet<string>(Properties.Resources.MasterNPCList.Split(',').Select(a => a.Trim()), StringComparer.OrdinalIgnoreCase);
        }

        // The list doesn't have every NPC, but a player's name is one word of only letters, so
        // anything else is an NPC too.
        public static bool IsNpc(string name)
        {
            return NPCs.Contains(name) || !name.All(char.IsLetter);
        }
    }
}

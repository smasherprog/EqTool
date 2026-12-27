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
    }
}

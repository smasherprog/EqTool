using EQToolShared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EQtoolsTests
{
    [TestClass]
    public class MasterNPCListTests
    {
        [TestMethod]
        [DataRow("Cleric of Zek")]
        [DataRow("a wulfware lonewolf")]
        [DataRow("Adjutant Pelurr")]
        [DataRow("Rlinf`Tae")]
        [DataRow("bonecrawler")] // has a stray space in the file
        [DataRow("a bloodforge captain")]
        [DataRow("Aglthin Dasmore")]
        public void NpcIsKnown(string name)
        {
            Assert.IsTrue(MasterNPCList.NPCs.Contains(name));
        }

        // With "You" in the list, your own hits on an NPC would look like two NPCs fighting.
        [TestMethod]
        public void YouAreNotAnNpc()
        {
            Assert.IsFalse(MasterNPCList.NPCs.Contains("You"));
        }

        [TestMethod]
        [DataRow("Zlandicar", true)] // one word, in the list
        [DataRow("Zordak Ragefir", true)] // not in the list, but no player's name has a space
        [DataRow("Vulak`Aerr inc", true)]
        [DataRow("Soandso", false)]
        public void IsNpcTellsMobsFromPlayers(string name, bool expected)
        {
            Assert.AreEqual(expected, MasterNPCList.IsNpc(name));
        }
    }
}

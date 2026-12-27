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
        [DataRow("bonecrawler")] // these have a stray space in the file
        [DataRow("A Vereor Tesserarius")]
        [DataRow("A Somber Vision")]
        [DataRow("Doo")]
        [DataRow("A Warped Sending")]
        [DataRow("A White Sending")]
        [DataRow("A Grey Sending")]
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
    }
}

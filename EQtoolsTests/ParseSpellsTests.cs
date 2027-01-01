using Autofac;
using EQTool.Models;
using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.Linq;

namespace EQtoolsTests
{
    [TestClass]
    public class ParseSpellsTests : BaseTestClass
    {
        // pigparse used to keep its own copy of the spells, and went on using that after the file changed
        [TestMethod]
        public void ChangedSpellFileIsUsedOnTheNextStart()
        {
            var real = File.ReadAllLines(Path.Combine(container.Resolve<EQToolSettings>().DefaultEqDirectory, "spells_us.txt"));
            var wolf = real.First(a => a.Contains("^Spirit of Wolf^"));
            var clarity = real.First(a => a.Contains("^Clarity^"));

            var folder = Directory.CreateTempSubdirectory();
            try
            {
                var file = Path.Combine(folder.FullName, "spells_us.txt");
                File.WriteAllLines(file, [wolf]);
                Assert.AreEqual("Spirit of Wolf", SpellsOnStart(folder.FullName));

                File.WriteAllLines(file, [wolf, clarity]);
                Assert.AreEqual("Spirit of Wolf, Clarity", SpellsOnStart(folder.FullName));
            }
            finally
            {
                folder.Delete(true);
            }
        }

        [TestMethod]
        [DataRow("Discordant Clarity", false)]
        [DataRow("Jedah's Conservation", false)]
        [DataRow("Fury of the Vah Shir", false)] // Luclin, though its id is among the Velious ones
        [DataRow("Focused Will Discipline", false)] // a later discipline
        [DataRow("Ancient: Feral Avatar", true)] // Velious
        [DataRow("Shield of Songs", true)] // only under one of P99's own ids
        [DataRow("Voiddance Discipline", true)] // P99's disciplines have later ids
        [DataRow("Shroud of Hate Recourse", true)]
        [DataRow("Static Strike", true)] // a later id, but the wiki has it
        public void OnlySpellsThroughVeliousAreKept(string spell, bool kept)
        {
            Assert.AreEqual(kept, container.Resolve<EQSpells>().AllSpells.ContainsKey(spell));
        }

        // later expansions reused these names; the built-in triggers use the first two for their icons
        [TestMethod]
        [DataRow("Wave of Flame", 1479)]
        [DataRow("Lightning Breath", 839)]
        [DataRow("Rage of Zek", 1933)]
        [DataRow("Harm Touch", 88)]
        public void ALaterSpellDoesNotReplaceTheVeliousOneWithItsName(string spell, int id)
        {
            Assert.AreEqual(id, container.Resolve<EQSpells>().AllSpells[spell].id);
        }

        private static string SpellsOnStart(string eqFolder)
        {
            var parser = new ParseSpells_spells_us(new EQToolSettings { DefaultEqDirectory = eqFolder });
            return string.Join(", ", parser.GetSpells().Select(a => a.name));
        }
    }
}

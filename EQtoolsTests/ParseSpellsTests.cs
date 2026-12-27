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

        private static string SpellsOnStart(string eqFolder)
        {
            var parser = new ParseSpells_spells_us(new EQToolSettings { DefaultEqDirectory = eqFolder });
            return string.Join(", ", parser.GetSpells().Select(a => a.name));
        }
    }
}

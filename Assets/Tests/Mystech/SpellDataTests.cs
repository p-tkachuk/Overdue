using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>A copy of the game that lacks something of what the spells go by.</summary>
    public sealed class SpellDataTests : SpellTestBase
    {
        [TestCase("no limits by colour")]
        [TestCase("limits that are cut off")]
        [TestCase("limits that are too long")]
        [TestCase("no colours of the target")]
        [TestCase("colours of the target that are cut off")]
        [TestCase("no grades")]
        [TestCase("a grade without a strength")]
        [TestCase("a strength of 0")]
        [TestCase("no amounts")]
        [TestCase("a grade without an amount")]
        [TestCase("a level that is not there")]
        [TestCase("a level without a number")]
        public void WithoutTheDataThereIsNoMystech(string fault)
        {
            var data = new SpellShelf();
            Spoil(data, fault);
            Use(data, new SpellBugs());
            NothingIsThere();
        }

        [Test]
        public void WithoutTheTablesOfBugsThereIsNone()
        {
            Use(new SpellShelf(), new SpellBugs(false));
            NothingIsThere();
        }

        [Test]
        public void TheEighthGradeIsNotAskedFor()
        {
            var data = new SpellShelf();
            data.Add(SpellShelf.GRADES, Values(data, SpellShelf.GRADES).Append(("output_8", "0")).ToArray());
            data.Add(SpellShelf.DAMAGES, Values(data, SpellShelf.DAMAGES).Append(("damage_8", "No Meadow")).ToArray());
            Use(data, new SpellBugs());
            Slot(0, 0, 2, 1, 2000);
            Assert.That(Look()?.Grade, Is.EqualTo(6));
        }

        private void NothingIsThere()
        {
            Slot(0, 0, 2, 1, 50);
            Assert.That(Look(), Is.Null);
            Assert.That(Spells.Rows(Device, Somebody()), Is.Empty);
            Assert.That(Spells.Powers(Device, 0, Somebody()), Is.Empty);
            Assert.That(
                (Spells.Bars(Device).Power, Spells.Bars(Device).Harmony, Spells.Affinity(Device, Somebody())),
                Is.EqualTo((0f, 0f, 0f)));
            Assert.That(Spells.Worth(Device, Somebody()), Is.Null);
        }

        private static void Spoil(SpellShelf data, string fault)
        {
            switch (fault)
            {
                case "no limits by colour": data.Tables.Remove("ColorLevels"); break;
                case "limits that are cut off": data.Tables["ColorLevels"] = new byte[216]; break;
                case "limits that are too long": data.Tables["ColorLevels"] = new byte[256]; break;
                case "no colours of the target": data.Tables.Remove("DefenderMultipliers"); break;
                case "colours of the target that are cut off":
                    data.Tables["DefenderMultipliers"] = data.Tables["DefenderMultipliers"].Take(252).ToArray();
                    break;
                case "no grades": data.Remove(SpellShelf.GRADES); break;
                case "a grade without a strength": Without(data, SpellShelf.GRADES, "output_7"); break;
                case "a strength of 0": Without(data, SpellShelf.GRADES, "output_2", "0"); break;
                case "no amounts": data.Remove(SpellShelf.DAMAGES); break;
                case "a grade without an amount": Without(data, SpellShelf.DAMAGES, "damage_7"); break;
                case "a level that is not there": data.Remove("Meadow 4"); break;
                case "a level without a number": data.Add("Meadow 1", ("xp_levels", "1")); break;
                default: throw new ArgumentException(fault);
            }
        }

        private static IEnumerable<(string, string)> Values(SpellShelf data, string name) =>
            data.Find(name).Keys.Select(key => (key, data.Find(name).Text(key))).ToList();

        // Puts another value into a record, or takes it out.
        private static void Without(SpellShelf data, string name, string key, string instead = null) => data.Add(
            name, Values(data, name).Where(one => one.Item1 != key)
                .Concat(instead == null ? Array.Empty<(string, string)>() : new[] { (key, instead) }).ToArray());
    }
}

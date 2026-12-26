using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The two lists from which a battle's player takes a spell.</summary>
    public sealed class SpellListTests : SpellTestBase
    {
        [Test]
        public void ALineNamesTheRowAndTheBugsInItsSlots()
        {
            Slot(0, 0, 1, 1, 10);
            Slot(1, 0, 6, 1, 10);
            Slot(1, 1, 6, 1, 10);
            Slot(1, 2, 0, 1, 10);
            IReadOnlyList<SpellRow> rows = Spells.Rows(Device, Somebody());
            Assert.That(rows.Select(one => one.Text), Is.EqualTo(new[] { "#1 doze", "#2 pale pale itch" }));
            Assert.That(rows.Select(one => one.Row), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(rows.Select(one => one.CanChoose), Is.All.True);
        }

        [Test]
        public void ALineCanBeChosenByTheRowOfTheLineAtItsPlaceFromTheEnd()
        {
            Slot(0, 0, 1, 5, 10);
            Slot(1, 0, 1, 20, 10);
            Slot(2, 0, 1, 12, 10);
            Assert.That(OpenWith(4.9f), Is.EqualTo(new[] { false, false, false }));
            Assert.That(OpenWith(5f), Is.EqualTo(new[] { false, false, true }));
            Assert.That(OpenWith(12.9f), Is.EqualTo(new[] { true, false, true }));
            Assert.That(OpenWith(20f), Is.EqualTo(new[] { true, true, true }));
            // What the cell gives at once does not count.
            Assert.That(OpenWith(20f, 1), Is.EqualTo(new[] { true, true, true }));
        }

        [Test]
        public void OneUseOfAWildRowTakesFourTimesItsCostToo()
        {
            WildOnEveryNode();
            Slot(0, 0, Bug.WILD, 98, 392);
            Assert.That(OpenWith(391f), Is.EqualTo(new[] { false }));
            Assert.That(OpenWith(392f), Is.EqualTo(new[] { true }));
        }

        [Test]
        public void ThePowersDoubleAndTheHighestComesFirst()
        {
            Slot(0, 0, 1, 5, 10);
            Slot(1, 0, 2, 9, 30);
            IReadOnlyList<SpellPower> powers = Spells.Powers(Device, 1, Somebody());
            Assert.That(powers.Select(one => one.Times), Is.EqualTo(new[] { 8, 4, 2, 1 }));
            Assert.That(powers.Select(one => one.Spell.Cost), Is.EqualTo(new[] { 72, 36, 18, 9 }));
            Assert.That(powers.Select(one => one.Spell.Strength), Is.EqualTo(new[] { 240, 120, 60, 30 }));
            Assert.That(powers.Select(one => one.Spell.Kind), Is.All.EqualTo(2));
        }

        [TestCase(40, 100f, 4)]
        [TestCase(39, 100f, 3)]
        [TestCase(100, 20.9f, 3)]
        [TestCase(100, 19.9f, 2)]
        [TestCase(5, 5f, 1)]
        [TestCase(4, 100f, 0)]
        public void OnlyWhatTheCellCanGiveAtOnceIsThere(int atOnce, float most, int count)
        {
            Slot(0, 0, 1, 5, 10);
            // What is left in the cell makes no line go away.
            Assert.That(
                Spells.Powers(Device, 0, Somebody(nrg: 0f, most: most, atOnce: atOnce)).Count, Is.EqualTo(count));
        }

        [Test]
        public void MarksTellLinesOfOneGradeApart()
        {
            // The grades are 1, 1, 1 and 2, and with one more in the slot 1, 1, 2 and 2.
            Slot(0, 0, 3, 1, 4);
            Assert.That(Texts(), Is.EqualTo(new[] { "kind 3 at 2", "kind 3 at 1 ^^", "kind 3 at 1 ^", "kind 3 at 1" }));
            Slot(0, 0, 3, 1, 5);
            Assert.That(Texts(), Is.EqualTo(new[] { "kind 3 at 2 ^", "kind 3 at 2", "kind 3 at 1 ^", "kind 3 at 1" }));
            Assert.That(Spells.Powers(Device, 0, Somebody())[0].Spell.Name, Is.EqualTo("kind 3 at 2"));
        }

        [Test]
        public void AWildSpellHasOnePower()
        {
            WildOnEveryNode();
            Slot(0, 0, Bug.WILD, 98, 392);
            Assert.That(Spells.Powers(Device, 0, Somebody()).Select(one => (one.Times, one.Text)),
                Is.EqualTo(new[] { (1, "kind 15 at 3") }));
        }

        [TestCase(SpellShelf.RUBY, 0, 1)]
        [TestCase(SpellShelf.RUBY, 1, 3)]
        [TestCase(SpellShelf.AMBER, 0, 4)]
        [TestCase(SpellShelf.AMBER, 1, 2)]
        [TestCase(SpellShelf.IVORY, 4, 1)]
        [TestCase(SpellShelf.RUBY, 7, 2)]
        [TestCase(SpellShelf.IVORY, 7, 4)]
        [TestCase(SpellShelf.GLASS, 6, 0)]
        [TestCase("Nobody", 6, 0)]
        public void ColoursLimitHowHighSomebodyCanGo(string name, int kind, int limit)
        {
            Slot(0, 0, kind, 1, 10);
            Assert.That(Lacks(Somebody(name)), Is.EqualTo(Enumerable.Range(0, 4).Reverse()
                .Select(step => step < limit ? SpellLack.Nothing : SpellLack.Harmony)));
        }

        [Test]
        public void TheWorstOfTheRowsBugsSaysTheLimit()
        {
            Slot(0, 0, 0, 1, 10);
            Slot(0, 1, 1, 1, 10);
            Slot(0, 2, 5, 1, 10);
            Slot(1, 0, 2, 1, 10);
            Assert.That(Lacks(Somebody(SpellShelf.AMBER)), Is.EqualTo(
                new[] { SpellLack.Harmony, SpellLack.Harmony, SpellLack.Nothing, SpellLack.Nothing }));
        }

        [Test]
        public void HarmonyIsNamedBeforeNrg()
        {
            Slot(0, 0, 1, 5, 10);
            Assert.That(Lacks(Somebody(SpellShelf.RUBY, nrg: 19.9f)), Is.EqualTo(
                new[] { SpellLack.Harmony, SpellLack.Nrg, SpellLack.Nothing, SpellLack.Nothing }));
            Assert.That(Lacks(Somebody(SpellShelf.IVORY, nrg: 20f)), Is.EqualTo(
                new[] { SpellLack.Nrg, SpellLack.Nothing, SpellLack.Nothing, SpellLack.Nothing }));
        }

        [Test]
        public void WithoutADeviceOrABugBothAreEmpty()
        {
            Assert.That(Spells.Rows(Device, Somebody()), Is.Empty);
            Assert.That(Spells.Powers(Device, 0, Somebody()), Is.Empty);
            Assert.That(Spells.Rows(null, Somebody()), Is.Empty);
            Assert.That(Spells.Powers(null, 0, Somebody()), Is.Empty);
        }

        private bool[] OpenWith(float nrg, int atOnce = 9000) =>
            Spells.Rows(Device, Somebody(nrg: nrg, atOnce: atOnce)).Select(one => one.CanChoose).ToArray();

        private string[] Texts() => Spells.Powers(Device, 0, Somebody()).Select(one => one.Text).ToArray();

        private SpellLack[] Lacks(Member user) =>
            Spells.Powers(Device, 0, user).Select(one => one.Lack).ToArray();
    }
}

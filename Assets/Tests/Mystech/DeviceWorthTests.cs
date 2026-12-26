using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The bars of a device, how it suits somebody, and what it is worth to him.</summary>
    public sealed class DeviceWorthTests : SpellTestBase
    {
        private const float NEAR = 0.001f;

        [TestCase(1, 0.75f)]
        [TestCase(20, 15f)]
        [TestCase(60, 22.5f)]
        [TestCase(150, 37.5f)]
        [TestCase(300, 52.5f)]
        [TestCase(500, 67.5f)]
        [TestCase(900, 82.5f)]
        [TestCase(1176, 89.4f)]
        public void PowerGrowsEvenlyBetweenTheSteps(int output, float power)
        {
            Slot(0, 0, 2, 1, output);
            Assert.That(Spells.Bars(Device).Power, Is.EqualTo(power).Within(NEAR));
        }

        [Test]
        public void PowerGoesByAllSlotsOfTheRow()
        {
            Slot(0, 0, 2, 1, 40);
            Slot(0, 1, 5, 1, 60);
            Assert.That(Spells.Bars(Device).Power, Is.EqualTo(30f).Within(NEAR));
        }

        [Test]
        public void HarmonyComparesWithWildBugsOnTheNodes()
        {
            // Three nodes and two of them, which is five times 56.
            Slot(0, 0, 2, 1, 40, WHITE | RED | YELLOW);
            Slot(0, 1, 5, 1, 30, WHITE | RED);
            Assert.That(Spells.Bars(Device).Harmony, Is.EqualTo(90f * 70 / 280).Within(NEAR));
        }

        [Test]
        public void TheFirstOfTheStrongestRowsSaysBoth()
        {
            Slot(0, 0, 2, 1, 19);
            Slot(1, 0, 2, 1, 20, WHITE | RED);
            Slot(2, 0, 2, 1, 20);
            Assert.That(Bars(), Is.EqualTo((15f, 90f * 20 / 112)).Within(NEAR));
        }

        [Test]
        public void AFullSetOfWildBugsFillsBoth()
        {
            WildOnEveryNode();
            Slot(1, 2, Bug.WILD, 98, 392);
            Slot(0, 0, 2, 14, 56);
            Assert.That(Bars(), Is.EqualTo((100f, 100f)));
        }

        [Test]
        public void AWildSlotThatPutsNothingOutIsLeftOut()
        {
            WildOnEveryNode();
            Node(3, 2);
            Slot(0, 0, Bug.WILD, 98, 0);
            Slot(0, 1, 2, 14, 56, WHITE | RED);
            Assert.That(Bars(), Is.EqualTo((21.75f, 45f)).Within(NEAR));
        }

        [Test]
        public void WhatPutsNothingOutHasEmptyBars()
        {
            Assert.That(Bars(), Is.EqualTo((0f, 0f)));
            Slot(0, 0, 2, 1, 0);
            Assert.That(Bars(), Is.EqualTo((0f, 0f)));
            WildOnEveryNode();
            Assert.That(Bars(), Is.EqualTo((0f, 0f)));
            Assert.That((Spells.Bars(null).Power, Spells.Bars(null).Harmony), Is.EqualTo((0f, 0f)));
        }

        [Test]
        public void AffinityGoesByTheRowThatSuitsBest()
        {
            Member amber = Somebody(SpellShelf.AMBER);
            Slot(0, 0, 0, 1, 10);
            Slot(0, 1, 2, 1, 10);
            Slot(1, 0, 3, 1, 1);
            Assert.That(Spells.Affinity(Device, amber), Is.EqualTo(75f));
            // This one would suit him better, but it puts nothing out.
            Slot(2, 0, 0, 1, 0);
            Assert.That(Spells.Affinity(Device, amber), Is.EqualTo(75f));
            Assert.That(Spells.Affinity(Device, Somebody(SpellShelf.GLASS)), Is.EqualTo(0f));
            Assert.That(Spells.Affinity(null, amber), Is.EqualTo(0f));
            Anew();
            Assert.That(Spells.Affinity(Device, amber), Is.EqualTo(0f));
        }

        [Test]
        public void AWildBugSuitsAsAWhiteOneDoes()
        {
            WildOnEveryNode();
            Slot(0, 0, Bug.WILD, 98, 392);
            Assert.That(Spells.Affinity(Device, Somebody(SpellShelf.AMBER)), Is.EqualTo(75f));
            Assert.That(Spells.Affinity(Device, Somebody(SpellShelf.RUBY)), Is.EqualTo(50f));
        }

        [Test]
        public void WorthAddsTheThreeUpAndIsWhole()
        {
            Slot(0, 0, 0, 1, 33);
            // 0.2 × 90 × 33 ÷ 56 + 0.4 × 25 × 3 + 0.4 × (15 + 15 × 13 ÷ 80), which is 47.58.
            Assert.That(Spells.Worth(Device, Somebody(SpellShelf.IVORY)), Is.EqualTo(47f));
            // 57.58
            Assert.That(Spells.Worth(Device, Somebody(SpellShelf.AMBER)), Is.EqualTo(57f));
        }

        [Test]
        public void WhatPutsNothingOutIsWorthNothing()
        {
            Assert.That(Spells.Worth(null, Somebody()), Is.Null);
            Assert.That(Spells.Worth(Device, Somebody()), Is.Null);
            Slot(0, 0, 2, 1, 0);
            Assert.That(Spells.Worth(Device, Somebody()), Is.Null);
            Slot(1, 0, 4, 1, 1);
            Assert.That(Spells.Worth(Device, Somebody()), Is.Not.Null);
        }

        private (float, float) Bars() => (Spells.Bars(Device).Power, Spells.Bars(Device).Harmony);
    }
}

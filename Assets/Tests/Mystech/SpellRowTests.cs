using System.Linq;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Which spell a row of a device is.</summary>
    public sealed class SpellRowTests : SpellTestBase
    {
        [Test]
        public void TheKindThatPutsOutTheMostTogetherSaysWhatItDoes()
        {
            Slot(0, 0, 5, 1, 10);
            Slot(0, 1, 2, 1, 6);
            Slot(0, 2, 2, 1, 6);
            Slot(1, 0, 7, 1, 50);
            Assert.That((Look().Kind, Look().Strength), Is.EqualTo((2, 12)));
            Assert.That((Look(1, 1).Kind, Look(1, 1).Strength), Is.EqualTo((7, 50)));
        }

        [Test]
        public void WhatTheNodesPutOutCountsOnlyBetweenEquals()
        {
            Slot(0, 0, 1, 1, 8);
            Slot(0, 1, 3, 1, 9);
            // 42 for kind 1, from two slots.
            Node(0, 1, Nodes.All);
            Assert.That((Look().Kind, Look().Strength), Is.EqualTo((3, 9)));
        }

        [Test]
        public void ANodeCountsForItsBugsKindWhicheverSlotCoversIt()
        {
            Slot(0, 0, 1, 1, 8, WHITE | RED);
            Slot(0, 1, 3, 1, 8);
            // Twice 6 for kind 1, and once 28 for kind 3, which only the slot of kind 1 covers.
            Node(0, 1);
            Node(1, 3, Nodes.All);
            Assert.That(Look().Kind, Is.EqualTo(3));
        }

        [Test]
        public void OfTwoKindsThatPutOutTheSameTheOneWithTheBetterFedNodesCounts()
        {
            Slot(0, 0, 1, 1, 8, WHITE | RED);
            Slot(0, 1, 3, 1, 8, WHITE | YELLOW);
            Node(0, 3);
            Node(1, 5);
            // It would tip the scales for kind 1, but no slot covers it.
            Node(4, 1, Nodes.All);
            Assert.That(Look().Kind, Is.EqualTo(3));
        }

        [Test]
        public void ANodeCountsForEachSlotThatCoversIt()
        {
            Slot(0, 0, 1, 1, 8, WHITE | RED);
            Slot(0, 1, 3, 1, 8, WHITE | YELLOW);
            Slot(0, 2, 5, 1, 1);
            // Both put out the same, but three slots cover white and one covers yellow.
            Node(0, 3, WHITE | RED);
            Node(2, 1, WHITE | RED);
            Assert.That(
                Bugs.Output(new Bug(3, WHITE | RED), 0), Is.EqualTo(Bugs.Output(new Bug(1, WHITE | RED), 2)));
            Assert.That(Look().Kind, Is.EqualTo(3));
        }

        [Test]
        public void ElseItIsTheLowerNumber()
        {
            Slot(0, 0, 6, 1, 8);
            Slot(0, 1, 4, 1, 8);
            Assert.That(Look().Kind, Is.EqualTo(4));
        }

        [Test]
        public void StrengthAndCostGrowWithTheTimes()
        {
            Slot(0, 0, 5, 7, 10);
            Slot(0, 1, 2, 4, 6);
            Assert.That((Look().Strength, Look().Cost), Is.EqualTo((10, 11)));
            Assert.That((Look(8).Strength, Look(8).Cost), Is.EqualTo((80, 88)));
        }

        [Test]
        public void ASlotWithAWildBugCostsFourTimes()
        {
            WildOnEveryNode();
            Slot(0, 0, Bug.WILD, 98, 392);
            Slot(0, 1, 2, 14, 56);
            Assert.That((Look().Kind, Look().Cost, Look(2).Cost), Is.EqualTo((Bug.WILD, 406, 812)));
        }

        [TestCase(2, 1)]
        [TestCase(3, 1)]
        [TestCase(19, 1)]
        [TestCase(20, 2)]
        [TestCase(99, 2)]
        [TestCase(100, 3)]
        [TestCase(1999, 5)]
        [TestCase(2000, 6)]
        [TestCase(8512, 6)]
        public void TheGradeIsTheLastThatTheStrengthHasReached(int strength, int grade)
        {
            Slot(0, 0, 2, 1, strength);
            Assert.That((Look().Grade, Look().Name), Is.EqualTo((grade, $"kind 2 at {grade}")));
        }

        [Test]
        public void TheGradeGrowsWithTheTimes()
        {
            Slot(0, 0, 4, 1, 63);
            Assert.That(new[] { 1, 2, 4, 8 }.Select(times => Look(times).Grade), Is.EqualTo(new[] { 2, 3, 3, 4 }));
        }

        [Test]
        public void ItNamesTheKindsThatFeedItFromTheNodes()
        {
            Slot(0, 0, 2, 1, 10, WHITE | RED);
            Slot(0, 1, 2, 1, 10, WHITE | Nodes.Purple);
            Node(0, 6);
            Node(1, 0, WHITE | YELLOW);
            Node(6, 0);
            // No slot of this row covers blue, and kind 4 puts out nothing on the node of its number.
            Node(5, 3);
            Slot(1, 0, 2, 1, 10, WHITE | Nodes.Cyan);
            Node(4, 4);
            Assert.That(Look().KindsOnNodes, Is.EqualTo(new[] { 0, 6 }));
            Assert.That(Look(1, 1).KindsOnNodes, Is.EqualTo(new[] { 6 }));
        }

        [Test]
        public void AWildBugInASlotCoversEveryNode()
        {
            // Still being filled, so the wild one puts nothing out yet.
            Slot(0, 0, Bug.WILD, 98, 0);
            Slot(0, 1, 2, 1, 10);
            Node(1, 0);
            Assert.That(Look().KindsOnNodes, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void WithoutABugInItsSlotsThereIsNone()
        {
            Slot(0, 0, 2, 1, 10);
            Assert.That(Look(1, 1), Is.Null);
            Assert.That(Spells.Look(null, 0, 1), Is.Null);
        }
    }
}

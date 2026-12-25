using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Things that can be picked up, and chests, by the key and by a click alike.</summary>
    public sealed class PickUpTests
    {
        [TestCase(Nature.Pickup, true)]
        [TestCase(Nature.Chest, true)]
        [TestCase(Nature.Nest, false)]
        [TestCase(Nature.Thing, false)]
        public void OneWithoutAnEntryIsPickedUp(Nature nature, bool isPickedUp)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity thing = sight.Add(new Vector3(100f, 0f, 0f), "box", nature);
            string[] once = isPickedUp ? new[] { $"pick up {thing.Number}" } : new string[0];
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(once));
            sight.Said.Clear();
            Assert.That(sight.Click().Said, Is.EqualTo(once));
        }

        [Test]
        public void AnEntryComesFirst()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity thing = sight.Add(new Vector3(100f, 0f, 0f), "box", Nature.Chest, "sequence", "3:4");
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 3:4 with {thing.Number}" }));
        }

        [Test]
        public void AnEmptyOneIsNoMoreThanAThing()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.Add(new Vector3(100f, 0f, 0f), "box", Nature.Chest);
            Entity other = sight.Add(new Vector3(0f, 100f, 0f), "box", Nature.Chest, "sequence", "3:4");
            one.IsEmpty = other.IsEmpty = true;
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
            sight.Look(new Vector3(0f, -60f, 60f), new Vector3(0f, 90f, 0f));
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 3:4 with {other.Number}" }));
        }

        [TestCase("3:4", "talk 3:4 with 1")]
        [TestCase("", "pick up 1")]
        public void ForHisSkillOnlyTheEntryForThatKeepsItFromBeingPickedUp(string forSkill, string said)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.Add(new Vector3(100f, 0f, 0f), "box", Nature.Pickup, "sequence", "3:4", "wsequence", forSkill);
            sight.Enter().Run.IsForSkill = true;
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { said }));
            sight.Said.Clear();
            Assert.That(sight.Click().Said, Is.EqualTo(new[] { said }));
        }
    }
}

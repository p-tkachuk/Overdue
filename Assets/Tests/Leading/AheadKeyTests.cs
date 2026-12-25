using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What the key chooses: what is ahead of the view.</summary>
    public sealed class AheadKeyTests
    {
        [Test]
        public void ItTalksToWhoIsAhead()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.AddSpeaker(100f);
            sight.AddSpeaker(140f, "100:2");
            sight.ChooseAhead();
            Assert.That(sight.Said, Is.EqualTo(new[] { $"talk 100:1 with {one.Number}" }));
            Assert.That(sight.Run.PointedAt, Is.EqualTo(one));
        }

        // 247.5 units from the view, which is 60 behind him, to the near side of who is there.
        [TestCase(196f, true)]
        [TestCase(199f, false)]
        public void WhoIsFartherThan247UnitsFromTheViewIsNot(float ahead, bool isChosen)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(ahead);
            Assert.That(sight.ChooseAhead().Said.Count, Is.EqualTo(isChosen ? 1 : 0));
            Assert.That(sight.Run.PointedAt != null, Is.EqualTo(isChosen));
        }

        [Test]
        public void ANarrowViewReachesLessFar()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(150f);
            sight.Look(new Vector3(-60f, 0f, 60f), Vector3.Zero, 60f);
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
        }

        [Test]
        public void ItGoesByTheViewAndNotByHisFace()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.Add(new Vector3(0f, 100f, 0f), "character_other", Nature.Character, "sequence", "7:7");
            sight.Look(new Vector3(0f, -50f, 100f), new Vector3(20f, 90f, 0f));
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 7:7 with {one.Number}" }));
        }

        [Test]
        public void WhatIsMadeToBeUsedIsUsedFromAnyDistance()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity door = sight.AddBody(
                new Vector3(800f, 0f, 0f), SolidsToPointAt.Block(new Vector3(0f, -50f, 0f), new Vector3(8f, 50f, 128f)),
                "sequence", "9999:9999");
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"0 uses {door.Number}" }));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, false)]
        [TestCase(Matter.CharacterFence, false)]
        [TestCase(Matter.Mist, false)]
        public void AWallIsInTheWay(Matter matter, bool isInTheWay)
        {
            Solid wall = SolidsToPointAt.Block(new Vector3(50f, -300f, 0f), new Vector3(60f, 300f, 300f), matter);
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f), wall);
            sight.AddSpeaker(100f);
            Assert.That(sight.ChooseAhead().Said.Count, Is.EqualTo(isInTheWay ? 0 : 1));
        }

        [Test]
        public void ThePanelOfALiftIsMetThoughItIsOnlyAFence()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Solid leaf = SolidsToPointAt.Block(
                new Vector3(0f, -20f, 0f), new Vector3(1f, 20f, 90f), Matter.PlayerFence);
            Entity panel = sight.AddBody(new Vector3(90f, 0f, 0f), leaf, "sequence", "71:1");
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 71:1 with {panel.Number}" }));
        }

        [Test]
        public void WhoHasNothingToSayIsInTheWayAndNotChosen()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.Add(new Vector3(80f, 0f, 0f), "crate", Nature.Thing);
            sight.AddSpeaker(120f);
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
            Assert.That(sight.Run.PointedAt, Is.Null);
        }

        [Test]
        public void ForHisSkillAnotherEntryCounts()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.Add(
                new Vector3(100f, 0f, 0f), "lock", Nature.Thing, "sequence", "100:1", "wsequence", "200:1");
            sight.Enter().Run.IsForSkill = true;
            sight.ChooseAhead();
            sight.Run.IsForSkill = false;
            sight.ChooseAhead();
            Assert.That(
                sight.Said, Is.EqualTo(new[] { $"talk 200:1 with {one.Number}", $"talk 100:1 with {one.Number}" }));
        }

        [Test]
        public void ForHisSkillWhoHasNoneOfThatIsNotChosen()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(100f);
            sight.Enter().Run.IsForSkill = true;
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
        }

        [TestCase(Holder.Talk, Things.Keys)]
        [TestCase(Holder.Scene, Things.Leader)]
        public void WhoHasTheKeysOrHimKeepsHimFromChoosing(Holder holder, Things things)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(100f);
            sight.Holds.Take(holder, things);
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
            sight.Holds.LetGo(holder, things);
            Assert.That(sight.ChooseAhead().Said.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheViewOfATalkCountsAsLongAsItStays()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(100f);
            Entity other = sight.Add(new Vector3(0f, 90f, 0f), "character_other", Nature.Character, "sequence", "5:5");
            sight.Holds.Take(Holder.Talk, Things.View);
            sight.Views[Holder.Talk] = new Eye(new Vector3(0f, 20f, 60f), new Vector3(0f, 90f, 0f), 90f);
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 5:5 with {other.Number}" }));
        }

        [Test]
        public void NothingIsChosenWhileTheTimeStandsStillOrNobodyLeads()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f)) { IsStill = true };
            sight.AddSpeaker(100f);
            sight.Frame();
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
            sight.IsStill = false;
            sight.Level.Leader = null;
            sight.Frame();
            Assert.That(sight.ChooseAhead().Said, Is.Empty);
            Assert.That(sight.Floating.IsShown, Is.False);
        }
    }
}

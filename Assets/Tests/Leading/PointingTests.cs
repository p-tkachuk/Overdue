using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What the mouse points at, and what a click chooses.</summary>
    public sealed class PointingTests
    {
        private const float CLOSE = 0.01f;

        [Test]
        public void AClickTalksToWhoIsPointedAt()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.AddSpeaker(100f);
            sight.Frame();
            Assert.That(sight.Said, Is.Empty);
            Assert.That(sight.Run.PointedAt, Is.EqualTo(one));
            Assert.That(sight.Click().Said, Is.EqualTo(new[] { $"talk 100:1 with {one.Number}" }));
            Assert.That(sight.Frame().Said.Count, Is.EqualTo(1));
        }

        // The line goes up or down so many units for each unit ahead, and across.
        [TestCase(320f, 240f, 0f, 0f, 90f)]
        [TestCase(480f, 240f, -0.5f, 0f, 90f)]
        [TestCase(0f, 240f, 1f, 0f, 90f)]
        [TestCase(320f, 120f, 0f, 0.375f, 90f)]
        [TestCase(320f, 480f, 0f, -0.75f, 90f)]
        [TestCase(480f, 240f, -0.28868f, 0f, 60f)]
        [TestCase(320f, 120f, 0f, 0.21651f, 60f)]
        public void ThePointerIsAPlaceInThePicture(float across, float down, float left, float up, float fieldOfView)
        {
            var sight = new MadeUpSight();
            sight.Look(new Vector3(-60f, 0f, 60f), Vector3.Zero, fieldOfView);
            sight.Pointer.Place = new Vector2(across, down);
            Vector3 way = sight.Go(200).Floating.Place - new Vector3(-60f, 0f, 60f);
            Assert.That(way.Y / way.X, Is.EqualTo(left).Within(0.001f));
            Assert.That(way.Z / way.X, Is.EqualTo(up).Within(0.001f));
        }

        [Test]
        public void ItGoesByTheAnglesOfTheView()
        {
            var sight = new MadeUpSight();
            sight.Look(Vector3.Zero, new Vector3(30f, 90f, 0f));
            sight.Pointer.Place = new Vector2(320f, 0f);
            Vector3 way = Vector3.Normalize(sight.Go(200).Floating.Place);
            double pitch = Math.Atan(0.75) - Math.PI / 6.0;
            Assert.That(way.X, Is.EqualTo(0f).Within(0.001f));
            Assert.That(way.Y, Is.EqualTo((float)Math.Cos(pitch)).Within(0.001f));
            Assert.That(way.Z, Is.EqualTo((float)Math.Sin(pitch)).Within(0.001f));
        }

        // From his place to where the line ends, 60 above the ground.
        [TestCase(179f, true)]
        [TestCase(181f, false)]
        public void WhoIsFartherThan180UnitsFromHimIsOutOfReach(float ahead, bool isInReach)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.AddSpeaker(ahead);
            Assert.That(sight.Click().Said.Count, Is.EqualTo(isInReach ? 1 : 0));
            Assert.That(sight.Run.PointedAt, Is.EqualTo(one));
        }

        [Test]
        public void WhatIsMadeToBeUsedHasToBeInReachToo()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Solid leaf = SolidsToPointAt.Block(new Vector3(0f, -50f, 0f), new Vector3(8f, 50f, 128f));
            Entity door = sight.AddBody(new Vector3(300f, 0f, 0f), leaf, "sequence", "9999:9999");
            Assert.That(sight.Click().Said, Is.Empty);
            door.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);
            Assert.That(sight.Click().Said, Is.EqualTo(new[] { $"0 uses {door.Number}" }));
        }

        // The view is behind him by so much. The thing is 190 units from him, and nearer than 198 to the view, or not.
        [TestCase(-10f, true)]
        [TestCase(30f, false)]
        public void AThingToPickUpIsInReachOfTheViewToo(float behind, bool isInReach)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.Add(new Vector3(200f, 0f, 0f), "box", Nature.Pickup);
            sight.Look(new Vector3(-behind, 0f, 30f), Vector3.Zero);
            Assert.That(sight.Click().Said.Count, Is.EqualTo(isInReach ? 1 : 0));
        }

        [TestCase("character_stiletto", true, 750f, true)]
        [TestCase("Character_Democratus", true, 750f, true)]
        [TestCase("character_stiletto", true, 770f, false)]
        [TestCase("character_stiletto", false, 750f, false)]
        [TestCase("character_somebody", true, 750f, false)]
        public void TwoReachFarWithTheirSkill(string leader, bool isForSkill, float ahead, bool isInReach)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.Leader.Kind = new EntityKind(leader, Nature.Member);
            sight.Add(new Vector3(ahead, 0f, 0f), "lock", Nature.Thing, "sequence", "1:1", "wsequence", "2:2");
            sight.Enter().Run.IsForSkill = isForSkill;
            Assert.That(sight.Click().Said.Any(), Is.EqualTo(isInReach));
        }

        [Test]
        public void TheLineEndsAtTenUnitsForEachDegree()
        {
            var sight = new MadeUpSight();
            Entity one = sight.AddSpeaker(849f);
            Assert.That(sight.Frame().Run.PointedAt, Is.EqualTo(one));
            one.PutAt(new Vector3(851f, 0f, 0f), Vector3.Zero);
            Assert.That(sight.Frame().Run.PointedAt, Is.Null);
        }

        [Test]
        public void WhoHasNothingToSayIsPointedAtAndNotChosen()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity crate = sight.Add(new Vector3(100f, 0f, 0f), "crate", Nature.Thing);
            Assert.That(sight.Click().Said, Is.Empty);
            Assert.That(sight.Run.PointedAt, Is.EqualTo(crate));
            crate.Stops = Stops.Nothing;
            Assert.That(sight.Frame().Run.PointedAt, Is.Null);
        }

        [TestCase(Holder.Talk, Things.Keys)]
        [TestCase(Holder.Scene, Things.Leader)]
        [TestCase(Holder.Talk, Things.Pointer)]
        public void WhoHasSomethingOfHisKeepsAClickFromChoosing(Holder holder, Things things)
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(100f);
            sight.Holds.Take(holder, things);
            Assert.That(sight.Click().Said, Is.Empty);
            Assert.That(sight.Floating.IsShown, Is.EqualTo(things != Things.Pointer));
            sight.Holds.LetGo(holder, things);
            Assert.That(sight.Click().Said.Count, Is.EqualTo(1));
        }

        [Test]
        public void WhileTheMouseTurnsTheViewNothingIsPointedAt()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.AddSpeaker(100f);
            sight.Frame().IsTurning = true;
            one.PutAt(new Vector3(0f, 300f, 0f), Vector3.Zero);
            Assert.That(sight.Click().Said, Is.Empty);
            Assert.That(sight.Floating.IsShown, Is.False);
            Assert.That(sight.Run.PointedAt, Is.EqualTo(one));
            sight.IsTurning = false;
            Assert.That(sight.Frame().Run.PointedAt, Is.Null);
            Assert.That(sight.Floating.IsShown);
        }

        [Test]
        public void AVariableTakesThePointerAway()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            Entity one = sight.AddSpeaker(100f);
            sight.Frame().Settings.Set("forcecursormode", "1");
            Assert.That(sight.Click().Said, Is.Empty);
            Assert.That(sight.Floating.IsShown, Is.False);
            Assert.That(sight.ChooseAhead().Said, Is.EqualTo(new[] { $"talk 100:1 with {one.Number}" }));
            sight.Settings.Set("forcecursormode", "0");
            Assert.That(sight.Click().Said.Count, Is.EqualTo(2));
        }

        [Test]
        public void ANewLevelGivesItBack()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.Settings.Set("forcecursormode", "1");
            sight.AddSpeaker(100f);
            Assert.That(sight.Click().Said.Count, Is.EqualTo(1));
        }

        [Test]
        public void WhileTheTimeStandsStillAllStaysAsItIs()
        {
            var sight = new MadeUpSight(SolidsToPointAt.Floor(0f));
            sight.AddSpeaker(100f);
            Vector3 place = sight.Frame().Floating.Place;
            Vector3 angles = sight.Floating.Angles;
            sight.IsStill = true;
            sight.Pointer.Place = new Vector2(100f, 100f);
            Assert.That(sight.Click().Said, Is.Empty);
            Assert.That(sight.Floating.IsShown);
            Assert.That(Vector3.Distance(sight.Floating.Place, place), Is.LessThan(CLOSE));
            Assert.That(sight.Floating.Angles, Is.EqualTo(angles));
        }
    }
}

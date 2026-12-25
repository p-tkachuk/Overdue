using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>
    /// What those show who walk on nothing: things, flyers, and who is in the air; and how it is found out who stands
    /// on the ground.
    /// </summary>
    public sealed class AirTests
    {
        private const float FAR_BELOW = -10000f;

        private MadeUpStage stage;

        [SetUp]
        public void SetUp() => stage = new MadeUpStage();

        [TestCase(Nature.Thing)]
        [TestCase(Nature.Pickup)]
        [TestCase(Nature.Chest)]
        [TestCase(Nature.Puppet)]
        public void AThingHoldsItsFirstFrame(Nature nature)
        {
            Entity thing = stage.Add(MadeUpStage.Kind(nature), MadeUpStage.CLERK);
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(thing, stage.ClerksModel["amb_a"].First), Is.True));
        }

        [Test]
        public void AThingThatIsPushedGoesOnByTheWay()
        {
            Entity thing = stage.Add(MadeUpStage.Kind(Nature.Puppet), MadeUpStage.CLERK);
            stage.Pass(0.3f);
            stage.Move(thing, new Vector3(3f, 4f, 0f));
            stage.Pass(1f, () => Assert.That(stage.NameOf(thing), Is.EqualTo("amb_a")));
            stage.Move(thing, Vector3.Zero);
            stage.Pass(0.2f);
            // As many frames as it has gone units.
            float gone = thing.Place.Length();
            AssertNear(thing, gone, 6);
            stage.Pass(1f);
            AssertNear(thing, gone, 6);
        }

        [TestCase(Nature.Character, -80f)]
        [TestCase(Nature.Puppet, 90f)]
        public void WhoFallsOrRisesJumps(Nature nature, float speed)
        {
            (Entity one, _) = stage.With(
                MadeUpStage.Kind(nature), ("amb_a", 6), ("walk_a", 4), ("jump_a", 50), ("jump_s", 5));
            stage.Floor.Height = FAR_BELOW;
            stage.Move(one, new Vector3(0f, 0f, speed));
            stage.Pass(0.35f);
            float start = stage.PlaceIn(one);
            stage.Pass(1.8f, () => Assert.That(stage.NameOf(one), Is.EqualTo("jump_a")));
            AssertNear(one, start + 18f, 50);
        }

        [Test]
        public void WhoCannotJumpShowsTheFirstFrameWhileHeFalls()
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("talk_a", 6), ("amb_a", 4));
            stage.Pass(0.5f);
            stage.Floor.Height = FAR_BELOW;
            stage.Move(one, new Vector3(0f, 0f, -80f));
            stage.Pass(0.35f);
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(one, 0), Is.True));
            stage.Floor.Height = one.Place.Z;
            stage.Move(one, Vector3.Zero);
            stage.Pass(0.35f);
            Assert.That(stage.NameOf(one), Is.EqualTo("amb_a"));
        }

        [Test]
        public void WhoWalksInTheAirHoldsHisOwn()
        {
            Entity clerk = stage.Clerk();
            stage.Floor.Height = -4.5f;
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(clerk, stage.ClerksModel["amb_a"].First), Is.True));
        }

        [TestCase(0f)]
        [TestCase(-3.5f)]
        [TestCase(6f, Description = "He is a little in the floor")]
        public void TheGroundIsLookedForALittleBelow(float height)
        {
            Entity clerk = stage.Clerk();
            stage.Floor.Height = height;
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a"));
        }

        [TestCase(0.75f, "walk_a")]
        [TestCase(0.6f, "amb_a")]
        public void ASteepSideIsNoGround(float up, string shown)
        {
            Entity clerk = stage.Clerk();
            stage.Floor.Normal = new Vector3(0f, -MathF.Sqrt(1f - up * up), up);
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo(shown));
        }

        [Test]
        public void WhoSitsInAThingIsOnTheGround()
        {
            Entity bench = stage.Add(MadeUpStage.Kind(Nature.Thing), MadeUpStage.CLERK);
            Entity clerk = stage.Clerk();
            stage.Floor.Height = FAR_BELOW;
            stage.Floor.Bench = bench;
            stage.Pass(0.45f);
            AssertNear(clerk, 4.5f, 6);
        }

        [Test]
        public void AFlyerNeedsNoGround()
        {
            Entity bird = stage.Add(MadeUpStage.Kind(Nature.Flyer), MadeUpStage.CLERK);
            stage.Floor.Height = FAR_BELOW;
            stage.Pass(0.45f);
            AssertNear(bird, 4.5f, 6);
            stage.Move(bird, new Vector3(40f, 0f, 25f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(bird), Is.EqualTo("walk_a"));
        }

        [TestCase(Nature.Flyer)]
        [TestCase(Nature.Character)]
        public void WhoHasNoGaitHoldsHisOwn(Nature nature)
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(nature, 0f, 0f), ("talk_a", 3), ("amb_a", 6));
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(one, 3), Is.True));
            stage.Move(one, new Vector3(5f, 0f, 0f));
            stage.Pass(1f, () => Assert.That(stage.NameOf(one), Is.EqualTo("amb_a")));
            stage.Move(one, Vector3.Zero);
            stage.Pass(0.2f);
            AssertNear(one, one.Place.X, 6);
        }

        [TestCase(5f)]
        [TestCase(300f)]
        public void WhoHasNoGaitButAModelThatWalksShowsItsFirstFrame(float speed)
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Scavenger, 0f, 0f), ("amb_a", 6), ("walk_a", 9));
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(one, 6), Is.True));
            stage.Move(one, new Vector3(speed, 0f, 0f));
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(one, 6), Is.True));
        }

        [TestCase(50f)]
        [TestCase(150f)]
        public void WhoseModelCannotWalkGoesOnByTheWay(float speed)
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("amb_a", 250), ("talk_a", 3));
            stage.Pass(0.1f);
            stage.Move(one, new Vector3(speed, 0f, 0f));
            stage.Pass(1.02f);
            float start = one.Place.X;
            float place = stage.PlaceIn(one);
            stage.Pass(1f, () => Assert.That(stage.NameOf(one), Is.EqualTo("amb_a")));
            float way = one.Place.X - start;
            Assert.That(way, Is.GreaterThan(0.8f * speed));
            Assert.That((stage.PlaceIn(one) - place + 250f) % 250f, Is.EqualTo(way).Within(2f));
        }

        [TestCase(1503.3f)]
        [TestCase(-2711.7f)]
        public void WhatIsPushedAtAnyHeightDoesNotFall(float height)
        {
            (Entity crate, _) = stage.With(MadeUpStage.Kind(Nature.Puppet), ("amb_a", 6), ("jump_a", 7));
            crate.PutAt(new Vector3(0f, 0f, height), Vector3.Zero);
            stage.Move(crate, new Vector3(33.3f, 7.7f, 0f));
            stage.Pass(3f, () => Assert.That(stage.NameOf(crate), Is.EqualTo("amb_a")));
        }

        [TestCase("sing_b")]
        [TestCase("amb_a", Description = "What everybody has at first")]
        public void WhoCannotDoHisOwnShowsTheFirstFrameUntilHeWalks(string own)
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("talk_a", 5), ("walk_a", 4));
            one.Animation.Own = own;
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(one, 0), Is.True));
            stage.Move(one, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(one), Is.EqualTo("walk_a"));
        }

        [TestCase(-64f)]
        [TestCase(-60f, Description = "He is a little in its floor")]
        public void WhoIsCarriedStands(float height)
        {
            Entity lift = stage.Add(MadeUpStage.Kind(Nature.Thing), null);
            lift.Stops = Stops.Body;
            lift.PutAt(new Vector3(0f, 0f, height), Vector3.Zero);
            Entity clerk = stage.Clerk();
            stage.Floor.Carrier = lift;
            stage.Move(lift, new Vector3(120f, 0f, 20f));
            stage.Move(clerk, new Vector3(120f, 0f, 20f));
            stage.Pass(0.35f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
            stage.Move(clerk, new Vector3(120f, 50f, 20f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a"));
        }

        [Test]
        public void NobodyIsCarriedByAnotherOne()
        {
            Entity other = stage.Clerk();
            other.PutAt(new Vector3(0f, 0f, -64f), Vector3.Zero);
            Entity clerk = stage.Clerk();
            stage.Floor.Carrier = other;
            stage.Move(other, new Vector3(50f, 0f, 0f));
            stage.Pass(0.35f);
            stage.Pass(0.5f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
        }

        [Test]
        public void TheGroundIsAskedForOnlyWhenItIsNeeded()
        {
            stage.Add(MadeUpStage.Kind(Nature.Thing), MadeUpStage.CLERK);
            stage.Add(MadeUpStage.Kind(Nature.Flyer), MadeUpStage.CLERK);
            stage.Add(MadeUpStage.Kind(Nature.Character, 0f, 0f), MadeUpStage.CLERK);
            stage.Clerk("default_anim", "talk_a");
            stage.Pass(1f);
            Assert.That(stage.Floor.Asked, Is.Zero);
            Entity clerk = stage.Clerk();
            stage.Pass(1f);
            Assert.That(stage.Floor.AskedFor, Is.SameAs(clerk));
            Assert.That(stage.Floor.Asked, Is.InRange(1, 12), "ten ticks");
        }

        // By at most as much as going over to it takes.
        private void AssertNear(Entity who, float expected, int count)
        {
            float place = stage.PlaceIn(who);
            float off = Math.Abs(place - expected % count);
            Assert.That(Math.Min(off, count - off), Is.LessThanOrEqualTo(1.2f), $"{place}, not {expected}");
        }
    }
}

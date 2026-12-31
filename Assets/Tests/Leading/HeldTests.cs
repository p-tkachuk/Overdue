using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>When it is not the player who moves him.</summary>
    public sealed class HeldTests
    {
        [TestCase(Holder.Talk, Things.Leader)]
        [TestCase(Holder.Scene, Things.Leader)]
        [TestCase(Holder.Menu, Things.Keys)]
        public void WhenSomebodyHasHimOrTheKeysHeComesToRest(Holder holder, Things things)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            walk.Holds.Take(holder, things);
            float from = walk.Leader.Place.X;
            Assert.That(walk.Frame().Run.IsLed, Is.False);
            walk.Go(1f);
            Assert.That(walk.Leader.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(walk.Leader.Place.X - from, Is.EqualTo(31f).Within(7f), "He is not stopped at once.");

            walk.Holds.LetGo(holder, things);
            Assert.That(walk.Go(1f).Speed, Is.EqualTo(240f).Within(5f));
            Assert.That(walk.Run.IsLed, Is.True);
        }

        [TestCase(Things.View)]
        [TestCase(Things.Pointer)]
        public void WhoHasOnlyTheViewOrThePointerLetsHimWalk(Things things)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Holds.Take(Holder.Talk, things);
            Assert.That(walk.Hold(MadeUpWalk.FORWARD).Go(1f).Speed, Is.EqualTo(240f).Within(5f));
        }

        // The view of a talk stays until he has gone some way, and the player looks then where he faces.
        [TestCase(MadeUpWalk.FORWARD, 0f)]
        [TestCase(MadeUpWalk.LEFT, 90f)]
        [TestCase(MadeUpWalk.RIGHT, -90f)]
        [TestCase(MadeUpWalk.BACK, 180f)]
        public void WhileATalkHasTheViewTheKeysSendHimStraightOnAndDoNotTurnHim(string key, float turn)
        {
            const float FACES = 30f;
            MadeUpWalk walk = OnOpenGround();
            walk.FramesPerSecond = 144;
            walk.Leader.PutAt(walk.Leader.Place, new Vector3(0f, FACES, 0f));
            walk.Holds.Take(Holder.Talk, Things.View);
            walk.Hold(key);
            for (int frame = 0; frame < walk.FramesPerSecond / 2; frame++)
            {
                walk.Yaw = walk.Leader.Angles.Y;
                walk.Frame();
            }

            Assert.That(walk.Leader.Angles.Y, Is.EqualTo(FACES));
            Assert.That(walk.Run.IsLed, Is.True);
            float way = MathF.Atan2(walk.Leader.Place.Y, walk.Leader.Place.X) * 180f / MathF.PI;
            Assert.That(MathF.IEEERemainder(way - FACES - turn, 360f), Is.Zero.Within(1f));
            Assert.That(new Vector2(walk.Leader.Place.X, walk.Leader.Place.Y).Length(), Is.GreaterThan(80f));

            walk.Holds.LetGo(Holder.Talk, Things.View);
            Assert.That(walk.Go(1f).Leader.Angles.Y - FACES - turn, Is.Zero.Within(1f), "Now they turn him.");
        }

        [Test]
        public void AfterATalkHeTurnsFromTheWayHeFacesThen()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.BACK).Go(1f);
            Assert.That(walk.Leader.Angles.Y, Is.EqualTo(180f).Within(1f));

            walk.Hold().Holds.Take(Holder.Talk, Things.View);
            walk.Leader.PutAt(walk.Leader.Place, Vector3.Zero);
            walk.Go(0.5f).Holds.LetGo(Holder.Talk, Things.View);
            walk.Hold(MadeUpWalk.BACK).Frame();
            Assert.That(walk.Leader.Angles.Y, Is.EqualTo(30f).Within(1f), "A sixth of the way, and not all of it.");
        }

        // A dialog can let go of him and leave him in what it had him play.
        [TestCase(ActKind.Once)]
        [TestCase(ActKind.Loop)]
        [TestCase(ActKind.Hold)]
        public void WhenTheKeysMoveHimHeGoesByHowHeMovesAgain(ActKind kind)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Leader.Animation.Ask(new Act("talk_a", kind));
            walk.Go(0.5f);
            Assert.That(walk.Leader.Animation.Asked, Has.Count.EqualTo(1), "As long as he stands he plays it.");

            walk.Hold(MadeUpWalk.FORWARD).Frame();
            Assert.That(walk.Leader.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhenAllThatHeWasAskedToPlayIsOverHeGoesByHowHeMovesToo()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Leader.Animation.Ask(new Act("talk_a", ActKind.Once));
            walk.Leader.Animation.Finish();
            Assert.That(walk.Frame().Leader.Animation.IsAsked, Is.True);

            walk.Hold(MadeUpWalk.FORWARD).Frame();
            Assert.That(walk.Leader.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhileATalkHasHimTheKeysDoNotEndWhatHePlays()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Holds.Take(Holder.Talk, Things.Leader);
            walk.Leader.Animation.Ask(new Act("talk_a", ActKind.Once));
            walk.Hold(MadeUpWalk.FORWARD).Go(0.5f);
            Assert.That(walk.Leader.Animation.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void HeFallsAlsoWhileATalkHasHim()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.At(0f, 0f, 200f).Holds.Take(Holder.Talk, Things.Leader);
            Assert.That(walk.Go(1f).Leader.Place.Z, Is.EqualTo(0f).Within(0.2f));
        }

        [TestCase(Driver.Walk)]
        [TestCase(Driver.Talk)]
        [TestCase(Driver.Scene)]
        public void WhoDrivesHimMovesHim(Driver driver)
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            walk.Holds.Take(Holder.Talk, Things.Leader);
            walk.Leader.Take(driver);
            var place = new Vector3(50f, 0f, 300f);
            walk.Leader.PutAt(place, new Vector3(0f, 120f, 0f));
            walk.Go(0.5f);
            Assert.That(walk.Leader.Place, Is.EqualTo(place), "He is not moved, and does not fall.");
            Assert.That(walk.Leader.Angles.Y, Is.EqualTo(120f));
            Assert.That(walk.Run.IsLed, Is.False);

            walk.Hold();
            walk.Leader.PutAt(new Vector3(50f, 0f, 0.05f), new Vector3(0f, 120f, 0f));
            walk.Leader.LetGo(driver);
            walk.Go(0.5f);
            Assert.That(walk.Leader.Place.X, Is.EqualTo(50f).Within(0.2f), "He has not kept his speed from before.");
            Assert.That(walk.Leader.Angles.Y, Is.EqualTo(120f));
        }

        // A dialog can let go of him before he has done what it told him.
        [Test]
        public void WhatHeWasSentToDoKeepsHimOnlyAsLongAsSomebodyHasHim()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Leader.Take(Driver.Walk);
            walk.Holds.Take(Holder.Talk, Things.Leader);
            walk.Hold(MadeUpWalk.FORWARD).Go(0.5f);
            Assert.That(walk.Leader.Place.X, Is.Zero);
            Assert.That(walk.Run.IsLed, Is.False);

            walk.Holds.LetGo(Holder.Talk, Things.Leader);
            Assert.That(walk.Go(1f).Speed, Is.EqualTo(240f).Within(5f));
            Assert.That(walk.Run.IsLed, Is.True);
        }

        [Test]
        public void HeIsDrivenByTheKeys()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Leader.Take(Driver.Mover);
            Assert.That(walk.Frame().Leader.Driver, Is.EqualTo(Driver.Keys));
        }

        [Test]
        public void WhileTheTimeStandsStillNothingHappens()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.AddZone(new Vector3(-50f), new Vector3(50f));
            walk.At(0f, 0f, 200f).Go(0.1f);
            walk.IsStill = true;
            Vector3 place = walk.Leader.Place;
            Vector3 velocity = walk.Leader.Velocity;
            walk.Hold(MadeUpWalk.FORWARD).Go(1f);
            Assert.That(walk.Leader.Place, Is.EqualTo(place));
            Assert.That(walk.Leader.Velocity, Is.EqualTo(velocity));
            Assert.That(walk.Movers.Touched, Is.Empty);
        }

        [Test]
        public void WhoeverLeadsIsWalked()
        {
            MadeUpWalk walk = OnOpenGround();
            Entity first = walk.Leader;
            Entity second = walk.AddSomebody(new Vector3(0f, 200f, 0.05f));
            walk.Hold(MadeUpWalk.FORWARD).Go(0.5f);
            walk.Level.Leader = second;
            walk.Go(1f);
            Assert.That(second.Place.X, Is.GreaterThan(200f));
            Assert.That(second.Driver, Is.EqualTo(Driver.Keys));
            Assert.That(first.Driver, Is.EqualTo(Driver.Nobody));

            Vector3 left = first.Place;
            walk.Go(0.5f);
            Assert.That(first.Place, Is.EqualTo(left));
        }

        [Test]
        public void WithoutALeaderNothingHappens()
        {
            MadeUpWalk walk = OnOpenGround();
            walk.Level.Leader = null;
            walk.Hold(MadeUpWalk.FORWARD);
            Assert.That(() => walk.Go(0.5f), Throws.Nothing);
            Assert.That(walk.Run.IsLed, Is.False);
            Assert.That(walk.Run.Met, Is.Empty);
        }

        private static MadeUpWalk OnOpenGround() => new MadeUpWalk(MadeUpSolids.Floor(0f));
    }
}

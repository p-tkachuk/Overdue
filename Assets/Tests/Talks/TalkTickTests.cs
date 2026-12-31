using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What those do in a tick who talk with each other.</summary>
    public sealed class TalkTickTests
    {
        private TalkStage stage;
        private Entity guard;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard");
        }

        [Test]
        public void TheyTurnToEachOther()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Tick();
            Assert.That(guard.Angles.Y, Is.EqualTo(335f).Within(TalkStage.DEGREE));
            Assert.That(stage.Hero.Angles.Y, Is.EqualTo(25f).Within(TalkStage.DEGREE));
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
            Assert.That(stage.Hero.Angles.Y, Is.EqualTo(90f).Within(TalkStage.DEGREE));
            Assert.That(guard.Talk.Turns, Is.False);
        }

        [Test]
        public void HeTurnsToWhereTheOtherOneIsNowAndThenKeepsThatWay()
        {
            stage.Begin("PlayerChar0", "guard", speakerTurns: false);
            stage.Tick();
            stage.Hero.PutAt(new Vector3(-100f, 100f, 0f), Vector3.Zero);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(180f).Within(TalkStage.DEGREE));

            stage.Hero.PutAt(Vector3.Zero, Vector3.Zero);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(180f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void WhoWalksStandsWhileHeTalks()
        {
            guard.Walk = new WalkState { Corner = stage.Add("corner") };
            guard.Take(Driver.Walk);
            guard.Velocity = new Vector3(40f, 0f, 0f);
            stage.Begin("guard", "PlayerChar0", speakerTurns: false);
            stage.Tick();
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(guard.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(guard.Angles.Y, Is.Zero);
        }

        [Test]
        public void TheLeaderIsNotTakenAsHeWouldNotFall()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Hero.Velocity = new Vector3(0f, 0f, -50f);
            stage.Tick();
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Keys));
            Assert.That(stage.Hero.Velocity.Z, Is.EqualTo(-50f));
        }

        // Another window can close meanwhile, and let go of him.
        [Test]
        public void ALeaderOfWhomSomebodyHasLetGoIsNotTakenByHisTalk()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Hero.Take(Driver.Walk);
            stage.Hero.Walk = new WalkState { StandsUntil = 500 };
            stage.Tick();
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Talk));

            stage.Holds.LetGo(Holder.Talk, Things.Leader);
            float yaw = stage.Hero.Angles.Y;
            stage.Tick(3);
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(stage.Hero.Angles.Y, Is.EqualTo(yaw));
        }

        [TestCase("wait")]
        [TestCase("errand")]
        [TestCase("path")]
        [TestCase("follows")]
        public void WhatTheLeaderHasToDoWaitsToo(string what)
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Hero.Take(Driver.Walk);
            stage.Hero.Walk = new WalkState
            {
                StandsUntil = what == "wait" ? 500 : 0, Errand = what == "errand" ? new Errand() : null,
                Corner = what == "path" ? guard : null, Follows = what == "follows" ? guard : null,
            };
            stage.Tick();
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Talk));

            stage.Hero.Walk = new WalkState();
            stage.Hero.LetGo(Driver.Walk);
            stage.Tick();
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Keys));
        }

        [Test]
        public void AWaitAndAnErrandDoNotEndATalk()
        {
            guard.Walk = new WalkState { StandsUntil = 500, Errand = new Errand() };
            guard.Take(Driver.Walk);
            stage.Begin("guard", "PlayerChar0");
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
            Assert.That(guard.Walk.StandsUntil, Is.EqualTo(500));
        }

        [Test]
        public void TheTurnOfAWaitBecomesOneToTheOther()
        {
            guard.Walk = new WalkState { StandsUntil = 500, TurnsTo = 90f };
            stage.Begin("guard", "PlayerChar0", speakerTurns: false);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Walk.TurnsTo, Is.Null);
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void WhoHasMadeTheTurnOfAWaitStaysAsHeIs()
        {
            guard.Walk = new WalkState { StandsUntil = 500, TurnsTo = 0f };
            stage.Begin("guard", "PlayerChar0", speakerTurns: false);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Walk.TurnsTo, Is.Null);
            Assert.That(guard.Angles.Y, Is.Zero);
        }

        [TestCase(Driver.Battle)]
        [TestCase(Driver.Scene)]
        public void WhomABattleOrASceneHasIsPassedOver(Driver driver)
        {
            stage.Begin("guard", "PlayerChar0");
            guard.Take(driver);
            guard.Velocity = Vector3.UnitX;
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.Zero);
            Assert.That(guard.Velocity, Is.EqualTo(Vector3.UnitX));
            guard.LetGo(driver);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE), "He goes on afterwards.");
        }

        [Test]
        public void WhenTheOtherOneIsGoneHeStandsAsHeIs()
        {
            stage.Add("clerk", new Vector3(-50f, 0f, 0f), 0f, Nature.Character);
            stage.Begin("guard", "clerk");
            stage.Level.Remove(guard.Talk.With);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Talk.IsTalking, Is.True);
            Assert.That(guard.Talk.Turns, Is.False);
            Assert.That(guard.Angles.Y, Is.Zero);
        }

        [Test]
        public void WhoseTalkOthersHaveEndedIsLeftAlone()
        {
            stage.Begin("guard", "PlayerChar0");
            stage.Tick();
            guard.Talk = null;
            guard.LetGo(Driver.Talk);
            float yaw = guard.Angles.Y;
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(guard.Talk, Is.Null);
            Assert.That(guard.Angles.Y, Is.EqualTo(yaw));
        }
    }
}

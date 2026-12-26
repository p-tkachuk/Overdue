using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What those do in the ticks after a talk.</summary>
    public sealed class TalkAfterTests
    {
        // The guard came into the level with this yaw, and faces the leader with the other one.
        private const float HOME = 45f;
        private const float TO_HERO = 270f;

        private TalkStage stage;
        private Entity guard;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard", HOME);
            guard.PutAt(guard.Place, new Vector3(0f, 180f, 0f));
        }

        [Test]
        public void HeFollowsTheLeaderWithHisEyes()
        {
            Watch(TalkStage.WATCH);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(TO_HERO).Within(TalkStage.DEGREE));
            stage.Hero.PutAt(new Vector3(-100f, 100f, 0f), Vector3.Zero);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(180f).Within(TalkStage.DEGREE));
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
        }

        [Test]
        public void WhenTheTimeIsOverHeTurnsToTheYawWithWhichHeCame()
        {
            Watch(TalkStage.WATCH);
            stage.Tick((int)TalkStage.WATCH - 1);
            Assert.That(guard.Angles.Y, Is.EqualTo(TO_HERO).Within(TalkStage.DEGREE));
            stage.Tick(TalkStage.TURN + 2);
            Assert.That(guard.Angles.Y, Is.EqualTo(HOME).Within(TalkStage.DEGREE));
            Assert.That(guard.Talk, Is.Null);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Nobody));
        }

        [TestCase(120f, 40f, true)]
        [TestCase(130f, 0f, false)]
        [TestCase(0f, 130f, false)]
        public void WhoGoesTooFarIsNotLookedAfter(float away, float up, bool isWatched)
        {
            Watch(500);
            stage.Hero.PutAt(guard.Place + new Vector3(0f, -away, up), Vector3.Zero);
            stage.Tick(2 * TalkStage.TURN);
            Assert.That(guard.Talk != null, Is.EqualTo(isWatched));
            Assert.That(guard.Angles.Y, Is.EqualTo(isWatched ? TO_HERO : HOME).Within(TalkStage.DEGREE));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhenNobodyIsThereToLookAfterHeTurnsBack(bool hasLeft)
        {
            Entity clerk = stage.Add("clerk");
            guard.Talk = new TalkState { With = hasLeft ? clerk : null, WatchesUntil = 500 };
            stage.Level.Remove(clerk);
            stage.Tick(2 * TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(HOME).Within(TalkStage.DEGREE));
        }

        [Test]
        public void HisPathWaitsUntilHeHasTurnedBack()
        {
            guard.Walk = new WalkState { Corner = stage.Add("corner") };
            guard.Take(Driver.Walk);
            guard.Animation.Ask(new Act("talk_a", ActKind.Loop));
            Watch(TalkStage.WATCH);
            stage.Tick((int)TalkStage.WATCH + 2);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(guard.Animation.IsAsked, Is.True);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(guard.Animation.IsAsked, Is.False, "He walks, and does not talk on.");
        }

        [Test]
        public void WhoHasNoWayPlaysOnWhenHeHasTurnedBack()
        {
            guard.Animation.Ask(new Act("sit_a", ActKind.Loop));
            guard.Talk = new TalkState { TurnsBack = true };
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Talk, Is.Null);
            Assert.That(guard.Animation.IsAsked, Is.True);
        }

        [Test]
        public void AWaitComesBeforeAll()
        {
            guard.Walk = new WalkState { StandsUntil = 500 };
            guard.Take(Driver.Walk);
            guard.Talk = new TalkState { With = stage.Hero, TurnsBack = true };
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(guard.Angles.Y, Is.EqualTo(180f));

            Watch(500);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Walk));
            guard.Walk.StandsUntil = 0;
            stage.Tick();
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
        }

        [Test]
        public void AnErrandComesBeforeLookingAfterButNotBeforeTurningBack()
        {
            guard.Walk = new WalkState { Errand = new Errand() };
            guard.Take(Driver.Walk);
            Watch(150);
            stage.Tick(2);
            Assert.That(guard.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(guard.Angles.Y, Is.EqualTo(180f));

            guard.Talk.TurnsBack = true;
            stage.Tick();
            Assert.That(guard.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(guard.Angles.Y, Is.EqualTo(155f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void AfterAnErrandHeStillTurnsBack()
        {
            guard.Walk = new WalkState { Errand = new Errand() };
            guard.Take(Driver.Walk);
            Watch(TalkStage.WATCH);
            stage.Tick(100);
            guard.Walk.Errand = null;
            guard.LetGo(Driver.Walk);
            stage.Tick(TalkStage.TURN);
            Assert.That(guard.Angles.Y, Is.EqualTo(HOME).Within(TalkStage.DEGREE));
        }

        private void Watch(long ticks) =>
            guard.Talk = new TalkState { With = stage.Hero, WatchesUntil = stage.Level.Ticks + ticks };
    }
}

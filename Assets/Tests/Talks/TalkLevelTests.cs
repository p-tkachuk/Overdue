using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Levels that come and go, and what a tick costs.</summary>
    public sealed class TalkLevelTests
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
        public void ALevelOfASaveGoesOn()
        {
            Level level = TalkStage.MakeLevel();
            stage.Enter(level);
            Entity clerk = stage.Add("clerk");
            Assert.That(stage.IsHeroHeld, Is.False);
            clerk.Talk = new TalkState { With = level.Leader, IsTalking = true, Turns = true };
            level.Leader.Talk = new TalkState { With = clerk, IsTalking = true };
            stage.Enter(level);
            Assert.That(stage.IsHeroHeld, Is.True);
            stage.Tick(TalkStage.TURN);
            Assert.That(clerk.Angles.Y, Is.EqualTo(270f).Within(TalkStage.DEGREE));
        }

        [Test]
        public void ALeaderWhoDoesNotTalkIsNotHeld()
        {
            stage.Hero.Talk = new TalkState { With = guard, WatchesUntil = 500 };
            stage.Enter();
            Assert.That(stage.IsHeroHeld, Is.False);
        }

        [Test]
        public void AllGoesToTheLevelThatWasEnteredLast()
        {
            stage.Enter(TalkStage.MakeLevel());
            Entity clerk = stage.Add("guard");
            stage.Begin("guard", "PlayerChar0");
            Assert.That(guard.Talk, Is.Null);
            Assert.That(clerk.Talk.IsTalking, Is.True);
        }

        [Test]
        public void AfterItIsLeftNothingHappens()
        {
            stage.Leave();
            stage.Begin("guard", "PlayerChar0", plays: "talk_a");
            Assert.That(guard.Talk, Is.Null);
            Assert.That(guard.Animation.IsAsked, Is.False);

            guard.Talk = new TalkState { With = stage.Hero, IsTalking = true };
            stage.End("guard", "PlayerChar0");
            stage.Stop("guard");
            Assert.That(guard.Talk.IsTalking, Is.True);
        }

        [Test]
        public void AViewIsNotForThisPiece()
        {
            Assert.That(() => stage.Look(), Throws.Nothing);
            Assert.That(stage.Holds.Of(Holding.Things.View), Is.EqualTo(Holding.Holder.Walking));
        }

        [Test]
        public void ATickMakesNoGarbage()
        {
            for (int number = 0; number < 1000; number++)
            {
                stage.Add("other");
            }

            stage.Begin("guard", "PlayerChar0");
            stage.Tick(200);
            guard.Talk = new TalkState { With = stage.Hero, WatchesUntil = 10000 };
            stage.Tick(200);
            long before = GC.GetAllocatedBytesForCurrentThread();
            stage.Tick(100);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(500));
            Assert.That(guard.Place, Is.EqualTo(new Vector3(0f, 100f, 0f)));
        }
    }
}

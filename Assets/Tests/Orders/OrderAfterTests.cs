using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The entries that run when somebody has done what he was told.</summary>
    public sealed class OrderAfterTests
    {
        private OrderStage stage;
        private Entity guard;

        [SetUp]
        public void Begin()
        {
            stage = new OrderStage();
            guard = stage.Add("guard", Vector3.Zero);
            guard.Walk = new WalkState { Finished = 3 };
        }

        [Test]
        public void AnEntryRunsOnceWhenHisNextErrandIsDone()
        {
            stage.Say("AI_SetCompletionCallback guard 5:0100");
            stage.Frame();
            Assert.That(stage.Said, Is.Empty);

            guard.Walk.Finished++;
            Assert.That(stage.Said, Is.Empty);
            stage.Frame();
            guard.Walk.Finished++;
            stage.Frame();
            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0100" }));
        }

        [Test]
        public void HeNeedsNotHaveWalkedBefore()
        {
            guard.Walk = null;
            stage.Say("AI_SetCompletionCallback guard 5:0100");
            stage.Frame();

            guard.Walk = new WalkState();
            stage.Frame();
            Assert.That(stage.Said, Is.Empty);
            guard.Walk.Finished++;
            stage.Frame();
            Assert.That(stage.Said, Has.Count.EqualTo(1));
        }

        [Test]
        public void AnEntryRunsWhenHisAnimationIsOver()
        {
            guard.Animation.Ask(new Act("gest_b", ActKind.Once));
            guard.Animation.Finish();
            guard.Animation.Ask(new Act("gest_a", ActKind.Once));
            stage.Say("ANIM_SetCallback guard 5:0100").Say("AI_SetCompletionCallback guard 5:0200");
            stage.Frame();
            Assert.That(stage.Said, Is.Empty);

            guard.Animation.Finish();
            stage.Frame();
            stage.Frame();
            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0100" }));
        }

        [Test]
        public void ASecondEntryTakesThePlaceOfTheFirst()
        {
            stage.Say("AI_SetCompletionCallback guard 5:0100").Say("AI_SetCompletionCallback guard 5:0200")
                .Say("AI_SetCompletionCallback guard");

            guard.Walk.Finished++;
            stage.Frame();

            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0200" }));
        }

        [Test]
        public void AnEntryCanAskForTheNextOne()
        {
            stage.Requests.Entries["5:0100"] = () => stage.Say("AI_SetCompletionCallback guard 5:0100")
                .Say("ANIM_SetCallback guard 5:0300");
            stage.Say("AI_SetCompletionCallback guard 5:0100");

            guard.Walk.Finished++;
            stage.Frame();
            stage.Frame();
            Assert.That(stage.Said, Has.Count.EqualTo(1));
            guard.Walk.Finished++;
            stage.Frame();
            Assert.That(stage.Said, Has.Count.EqualTo(2));
        }

        [Test]
        public void EntriesRunInTheOrderOfTheNumbersAndThoseForAnimationsLast()
        {
            Entity clerk = stage.Add("clerk", Vector3.Zero);
            clerk.Walk = new WalkState();
            guard.Animation.Ask(new Act("gest_a", ActKind.Once));
            stage.Say("ANIM_SetCallback guard 5:0300").Say("AI_SetCompletionCallback clerk 5:0200")
                .Say("AI_SetCompletionCallback guard 5:0100");

            guard.Animation.Finish();
            clerk.Walk.Finished++;
            guard.Walk.Finished++;
            stage.Frame();

            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0100", "entry 5:0200", "entry 5:0300" }));
        }

        [Test]
        public void AnEntryCanTakeAwaySomebodyWhoseEntryIsDueToo()
        {
            Entity clerk = stage.Add("clerk", Vector3.Zero);
            clerk.Walk = new WalkState();
            stage.Requests.Entries["5:0100"] = () => stage.Say("AI_DestroyEntity clerk");
            stage.Say("AI_SetCompletionCallback guard 5:0100").Say("AI_SetCompletionCallback clerk 5:0200");

            clerk.Walk.Finished++;
            guard.Walk.Finished++;
            stage.Frame();
            stage.Frame();

            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0100" }));
        }

        [Test]
        public void AnEntryWaitsOnWhenHeIsReleased()
        {
            stage.Say("AI_GrabEntity guard h").Say("AI_SetCompletionCallback h 5:0100").Say("AI_ReleaseEntity h");

            guard.Walk.Finished++;
            stage.Frame();

            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0100" }));
        }

        [Test]
        public void TheEntryOfOneWhoIsGoneNeverRuns()
        {
            stage.Say("AI_SetCompletionCallback guard 5:0100");
            guard.Walk.Finished++;
            stage.Say("AI_DestroyEntity guard");
            stage.Frame();

            Entity clerk = stage.Add("clerk", Vector3.Zero);
            clerk.Walk = new WalkState();
            stage.Say("AI_SetCompletionCallback clerk 5:0200");
            clerk.Walk.Finished++;
            stage.Leave();
            stage.Frame();

            Assert.That(stage.Said, Is.Empty);
        }

        [Test]
        public void WaitingMakesNoGarbage()
        {
            stage.Say("AI_SetCompletionCallback guard 5:0100").Say("ANIM_SetCallback guard 5:0200");
            stage.Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int frame = 0; frame < 1000; frame++)
            {
                stage.Frame();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        [Test]
        public void OneWhoIsGoneHoldsNobodyUp()
        {
            Entity other = stage.Add("other", Vector3.Zero);
            other.Walk = new WalkState();

            stage.Say("AI_SetCompletionCallback guard 5:0100").Say("AI_SetCompletionCallback other 5:0200")
                .Say("AI_DestroyEntity guard");
            guard.Walk.Finished++;
            other.Walk.Finished++;
            stage.Frame();

            Assert.That(stage.Said, Is.EqualTo(new[] { "entry 5:0200" }));
        }
    }
}

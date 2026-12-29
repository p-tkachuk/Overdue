using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What is asked of the walks.</summary>
    public sealed class OrderWalkTests
    {
        private OrderStage stage;
        private Entity guard;
        private Entity gate;

        [SetUp]
        public void Begin()
        {
            stage = new OrderStage();
            guard = stage.Add("guard", new Vector3(100f, 0f, 0f));
            gate = stage.Add("gate", new Vector3(100f, 50f, 9f), "sequence", "4:1");
            gate.PutAt(gate.Place, new Vector3(10f, 45f, 0f));
        }

        [TestCase("AI_WaitAndFace guard 2.5 gate", "stands 2.5 facing 90")]
        [TestCase("AI_WaitAndFace guard -1 4:1", "stands -1 facing 90")]
        [TestCase("AI_WaitAndFace guard -1 PlayerChar0", "stands -1 facing 167")]
        [TestCase("AI_Wait guard 3", "stands 3")]
        [TestCase("AI_Wait guard 0", "stands 0")]
        [TestCase("AI_Wait guard -1", "stops")]
        [TestCase("AI_FollowRigid guard gate 80", "follows 4 at 80")]
        [TestCase("AI_Path guard gate", "goes along gate")]
        public void HeIsToldSo(string line, string asked)
        {
            guard.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);

            stage.Say(line);

            string expected = $"{guard.Number} {asked}".Replace("follows 4", $"follows {gate.Number}");
            Assert.That(stage.Said, Is.EqualTo(new[] { expected }));
        }

        [TestCase("AI_WaitAndFace guard -1 nowhere")]
        [TestCase("AI_WaitAndFace guard gate")]
        [TestCase("AI_SeekAndFace guard nowhere gate")]
        [TestCase("AI_SeekAndFace guard gate nowhere")]
        [TestCase("AI_SeekAndFace guard 4:1")]
        [TestCase("AI_Seek guard nowhere")]
        [TestCase("AI_SeekAndTouch guard nowhere")]
        [TestCase("AI_FollowRigid guard nowhere 80")]
        public void WithoutTheOneOfThatNameNothingIsAsked(string line)
        {
            stage.Say(line);

            Assert.That(stage.Said, Is.Empty);
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhoeverIsHeldIsLetGoToFollow()
        {
            stage.Say("AI_GrabEntity guard g");
            Assert.That(guard.Walk.IsKept, Is.True);

            stage.Say("AI_FollowRigid guard nowhere 80");
            Assert.That(guard.Walk.IsKept, Is.True);

            stage.Say("AI_FollowRigid guard gate 80");
            Assert.That(guard.Walk.IsKept, Is.False);
        }

        [Test]
        public void HeGoesToTheNearestPlaceOfANameAndTurnsAsItDoes()
        {
            stage.Add("gate", new Vector3(100f, 0f, 400f), "angle", "1").PutAt(new Vector3(100f, 20f, 400f),
                new Vector3(0f, 200f, 0f));

            stage.Say("AI_SeekAndFace guard gate");

            Errand errand = stage.Walks.Errand;
            Assert.That(stage.Said, Is.EqualTo(new[] { guard.Number + " is sent at once" }));
            Assert.That(errand.Place, Is.EqualTo(new Vector3(100f, 20f, 400f)));
            Assert.That(errand.Yaw, Is.EqualTo(200f));
            Assert.That(errand.Reach, Is.EqualTo(32f));
            Assert.That(errand.IsExact, Is.True);
            Assert.That(errand.After, Is.Null);
        }

        [Test]
        public void HeCanTurnThereToSomebodyElse()
        {
            stage.Add("tree", new Vector3(50f, 50f, 0f), "sequence", "4:2");

            stage.Say("AI_SeekAndFace guard gate 4:2");

            Assert.That(stage.Walks.Errand.Yaw, Is.EqualTo(180f).Within(0.001f));
            Assert.That(stage.Walks.Errand.Place, Is.EqualTo(gate.Place));
        }

        [Test]
        public void TheViewFollowsTheLeaderBeforeHeIsSent()
        {
            stage.Say("AI_SeekAndFace hero gate");

            Assert.That(stage.Said, Is.EqualTo(new[] { "camera 1", "1 is sent at once" }));
        }

        [TestCase(0f, 50f, 90)]
        [TestCase(-50f, 0f, 180)]
        [TestCase(0f, -50f, 270)]
        [TestCase(0f, 0f, 0)]
        public void AYawGoesFrom0UpTo360(float x, float y, int yaw)
        {
            stage.Add("tree", guard.Place + new Vector3(x, y, 0f));

            stage.Say("AI_WaitAndFace guard 5 tree");

            Assert.That(stage.Said, Is.EqualTo(new[] { $"{guard.Number} stands 5 facing {yaw}" }));
        }

        [Test]
        public void HeSeeksOneByAnyNameWhenHisWaitIsOver()
        {
            stage.Say("AI_Seek guard 4:1");

            Errand errand = stage.Walks.Errand;
            Assert.That(stage.Said, Is.EqualTo(new[] { guard.Number + " is sent" }));
            Assert.That((errand.Place, errand.Reach, errand.Yaw, errand.IsExact, errand.After),
                Is.EqualTo((gate.Place, 24f, (float?)null, false, (Entity)null)));
        }

        [Test]
        public void HeGoesAfterSomebody()
        {
            stage.Say("AI_SeekAndTouch guard PlayerChar0");

            Assert.That(stage.Said, Is.EqualTo(new[] { guard.Number + " is sent at once" }));
            Assert.That(stage.Walks.Errand.After, Is.SameAs(stage.Hero));
        }

        [TestCase("gate", Driver.Nobody)]
        [TestCase("nowhere", Driver.Talk)]
        public void WhoeverIsSentAlongAPathStopsTalking(string corner, Driver driver)
        {
            guard.Take(Driver.Talk);

            stage.Say("AI_Path guard " + corner);

            Assert.That(guard.Driver, Is.EqualTo(driver));
        }

        [TestCase("AI_AvoidEnts guard false", false, true, false)]
        [TestCase("AI_AvoidEnts guard F", false, true, false)]
        [TestCase("AI_AvoidEnts guard True", true, false, false)]
        [TestCase("AI_AvoidEnts guard 0", true, true, false)]
        [TestCase("AI_NoEntCollision guard true", false, true, true)]
        [TestCase("AI_NoEntCollision guard no", false, false, false)]
        public void WhatIsInHisWayCanBeLess(string line, bool passesBefore, bool passesOthers, bool passesFences)
        {
            guard.Walk = passesBefore ? new WalkState { PassesOthers = true } : null;

            stage.Say(line);

            Assert.That(guard.Walk?.PassesOthers ?? false, Is.EqualTo(passesOthers));
            Assert.That(guard.Walk?.PassesFences ?? false, Is.EqualTo(passesFences));
        }

        [Test]
        public void ANoGivesNothingBack()
        {
            stage.Say("AI_NoEntCollision guard true").Say("AI_NoEntCollision guard false");

            Assert.That((guard.Walk.PassesOthers, guard.Walk.PassesFences), Is.EqualTo((true, true)));
        }
    }
}

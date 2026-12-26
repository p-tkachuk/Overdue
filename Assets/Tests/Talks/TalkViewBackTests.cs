using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;

namespace Overdue.Tests
{
    /// <summary>When the player has his own view again.</summary>
    internal sealed class TalkViewBackTests
    {
        [Test]
        public void AWindowThatSaysSoGivesTheViewBackAsItCloses()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            stage.Go().Open("anna", "hero", new WindowView { Restores = 1 });
            stage.View.LookBack();
            Assert.That(stage.HasTheView, Is.False, "Whatever the window before said.");
        }

        [Test]
        public void AfterAnyOtherWindowItStaysUntilTheLeaderWalks()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            stage.IsHeroFree = true;
            Walk(stage, 5f, 9);
            Assert.That(stage.HasTheView, Is.True, "The window is still open.");
            stage.GoToTick();
            stage.View.LookBack();
            stage.Go(9);
            Assert.That(stage.HasTheView, Is.True, "Nobody walks.");
            Walk(stage, 5f, 2);
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void ACreepIsNoWalk()
        {
            TalkViewStage stage = Free();
            Walk(stage, 0.3f, 50);
            Assert.That(stage.HasTheView, Is.True, "Less than 2 units in each tick.");
            Walk(stage, 0.7f, 10);
            Assert.That(stage.HasTheView, Is.False, "More than 2 units in a tick, and less in each frame.");
        }

        [Test]
        public void ALeaderWhoIsHeldCanBeMoved()
        {
            TalkViewStage stage = Free();
            stage.IsHeroFree = false;
            Walk(stage, 5f, 20);
            Assert.That(stage.HasTheView, Is.True);
        }

        [Test]
        public void ItDoesNotComeWhileHeWalks()
        {
            var stage = new TalkViewStage { IsHeroFree = true };
            Walk(stage, 5f, 2);
            stage.Say("cam_anoxmariomode 1", "cam_from 0 0 500", "cam_to anna");
            Assert.That(stage.HasTheView, Is.False);
        }

        [TestCase(639f, 240f, 9f, 0f)]
        [TestCase(0f, 240f, -9f, 0f)]
        [TestCase(320f, 479f, 0f, 9f)]
        [TestCase(320f, 0f, 0f, -9f)]
        public void AMousePushedAgainstAnEdgeGivesTheViewBack(float x, float y, float right, float down)
        {
            TalkViewStage stage = Free();
            stage.Pointer.Place = new Vector2(x, y);
            stage.Pointer.Step = new Vector2(right, down);
            stage.Go(3);
            stage.Pointer.Step = Vector2.Zero;
            stage.Go();
            stage.Pointer.Step = new Vector2(right, down);
            stage.Go(3);
            Assert.That(stage.HasTheView, Is.True, "Three frames, and three more.");
            stage.Go();
            Assert.That(stage.HasTheView, Is.False, "The fourth on end.");
        }

        [TestCase(630f, 240f, 9f, 0f)]
        [TestCase(639f, 240f, -9f, 0f)]
        [TestCase(639f, 240f, 0f, 9f)]
        public void AnyOtherMoveOfTheMouseLeavesIt(float x, float y, float right, float down)
        {
            TalkViewStage stage = Free();
            stage.Pointer.Place = new Vector2(x, y);
            stage.Pointer.Step = new Vector2(right, down);
            Assert.That(stage.Go(20).HasTheView, Is.True);
        }

        [Test]
        public void ALineGivesItBackOnceNoWindowKeepsIt()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            stage.Say("cam_restore");
            Assert.That(stage.HasTheView, Is.True, "The window had kept it.");
            stage.SayToConsole("cam_restore");
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void TheNextWindowKeepsItAnew()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            stage.Open("anna", "hero");
            stage.View.LookBack();
            stage.View.LookBack();
            Assert.That(stage.HasTheView, Is.False, "It is kept once, not once for each window.");
        }

        [Test]
        public void AnEndThatLeavesTheLevelIsNoEndAnyMore()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_to anna");
            stage.Level.Remove(stage.Anna);
            stage.Go(TalkViewStage.LONG).AssertLooksAt(new Vector3(0f, 0f, 72f));
            stage.Say("cam_from " + stage.Add("ben", new Vector3(0f, 300f, 0f)).Words["targetname"]).Go();
            stage.Level.Remove(stage.Level.Entities[stage.Level.Entities.Count - 1]);
            stage.Go();
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void WithoutALeaderItWaits()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero");
            Vector3 place = stage.Go(3).Eye.Place;
            stage.Level.Leader = null;
            stage.IsHeroFree = true;
            stage.Go(9).AssertPlace(place, within: 0.05f);
        }

        // The view is the talk's, but nothing keeps it or the leader.
        private static TalkViewStage Free()
        {
            var stage = new TalkViewStage { IsHeroFree = true };
            stage.Say("cam_from 0 0 500", "cam_to anna").Go(TalkViewStage.LONG);
            return stage;
        }

        // He goes so far along X in each of so many frames.
        private static void Walk(TalkViewStage stage, float step, int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                stage.Hero.StepTo(stage.Hero.Place + new Vector3(step, 0f, 0f), stage.Hero.Angles);
                stage.Go();
            }
        }
    }
}

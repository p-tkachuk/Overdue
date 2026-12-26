using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the walking view takes over, and what the next window begins with in the same moment.</summary>
    internal sealed class TalkViewHandOverTests
    {
        private static readonly Vector3 far = new Vector3(1000f, 0f, 500f);

        [Test]
        public void OfALeaderWhoIsHeldTheWalkingViewIsThereAtOnce()
        {
            TalkViewStage stage = Closing();
            bool wasItsOwn = false;
            stage.Walking.GoesOn = () => wasItsOwn = stage.HasTheView;
            stage.View.LookBack();
            AssertAsked(stage, zips: 1, frames: 0);
            Assert.That(wasItsOwn, Is.False, "It lets go of the view first.");
            stage.View.LookBack();
            AssertAsked(stage, zips: 1, frames: 0);
        }

        [Test]
        public void OfALeaderWhoIsFreeItGoesAFrameOn()
        {
            // As in a talk of his own, whose end lets go of him before the window gives the view back.
            TalkViewStage stage = Closing();
            stage.IsHeroFree = true;
            stage.View.LookBack();
            AssertAsked(stage, zips: 0, frames: 1);
        }

        [TestCase("cam_restore")]
        [TestCase("cam_anoxmariomode 0")]
        [TestCase("caminit")]
        [TestCase("cam_from null")]
        public void ALineDoesTheSame(string line)
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from anna").Go();
            stage.Say(line);
            Assert.That(stage.HasTheView, Is.False);
            AssertAsked(stage, zips: 1, frames: 0);
            stage.IsHeroFree = true;
            stage.Say("cam_from anna").Go();
            stage.IsHeroFree = false;
            stage.Holds.Take(Holder.Scene, Things.Leader | Things.View);
            stage.Say(line);
            AssertAsked(stage, zips: 2, frames: 0);
        }

        [Test]
        public void WithoutTheViewALineHandsNothingOver()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_restore", "cam_anoxmariomode 0", "caminit", "cam_from null", "cam_to null");
            AssertAsked(stage, zips: 0, frames: 0);
        }

        [Test]
        public void AWindowThatKeepsTheViewHandsNothingOver()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero");
            stage.View.LookBack();
            AssertAsked(stage, zips: 0, frames: 0);
        }

        [Test]
        public void WhenTheLeaderWalksItsNextFrameIsSoonEnough()
        {
            var stage = new TalkViewStage { IsHeroFree = true };
            stage.Say("cam_from anna").Go();
            stage.Hero.StepTo(new Vector3(9f, 0f, 0f), Vector3.Zero);
            stage.Go();
            Assert.That(stage.HasTheView, Is.False);
            AssertAsked(stage, zips: 0, frames: 0);
        }

        [Test]
        public void ToABattleItHandsNothingOver()
        {
            TalkViewStage stage = Closing();
            stage.Holds.Take(Holder.Battle, Things.View);
            stage.Go();
            AssertAsked(stage, zips: 0, frames: 0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheNextWindowBeginsWhereTheWalkingViewHasGone(bool isFree)
        {
            TalkViewStage stage = Closing();
            stage.Go(TalkViewStage.LONG);
            stage.Hero.PutAt(Vector3.Zero, new Vector3(0f, 80f, 0f));
            stage.Walking.GoesOn = () => stage.Views[Holder.Walking] = new Eye(far, new Vector3(0f, 90f, 0f), 90f);
            stage.IsHeroFree = isFree;
            stage.View.LookBack();
            stage.IsHeroFree = false;
            stage.Open(new WindowView { From = "0 0 500", To = "anna" });
            stage.AssertPlace(far, within: 21f);
            Assert.That(stage.Hero.Angles.Y, Is.EqualTo(80f), "He is turned only by who walked him before.");
        }

        // A window is open that gives the view back as it closes.
        private static TalkViewStage Closing()
        {
            var stage = new TalkViewStage();
            stage.Open("anna", "hero", new WindowView { Restores = 1 });
            return stage.Go();
        }

        private static void AssertAsked(TalkViewStage stage, int zips, int frames)
        {
            Assert.That(stage.Walking.Zips, Is.EqualTo(zips), "How often it was told to be there at once.");
            Assert.That(stage.Walking.Frames, Is.EqualTo(frames), "How often it was asked for a frame.");
        }
    }
}

using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>
    /// The net. Oda stands on the first spot and Gnaw on the second. A way leads there and back, another one from the
    /// first to the third, which is higher, and one to the first from the fourth only. Two spots are free.
    /// </summary>
    public class MarkNetTests
    {
        private const float ALPHA = 0.12f;
        private const int FRAMES_TO_RISE = 16;

        private static readonly Vector3 THIRD = new Vector3(0f, 150f, 60f);
        private static readonly Vector3 WHITE = Vector3.One;
        private static readonly Vector3 ABOVE = new Vector3(0f, 0f, 100f);

        // The colour of the upper side of a beam at the time 0.
        private static readonly Vector3 COLOR = new Vector3(0.7502f, 1f, 0.7502f);

        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Oda.Spot = stage.Lay(Vector3.Zero, 3, 2, 9);
            stage.Gnaw.Spot = stage.Lay(new Vector3(200f, 0f, 0f), 1);
            stage.Lay(THIRD);
            stage.Lay(new Vector3(-200f, 0f, 0f), 1);
            stage.Battle.IsStepping = true;
        }

        private void Click(int frames = 40)
        {
            stage.Battle.StepClicks++;
            for (int frame = 0; frame < frames; frame++)
            {
                stage.Frame();
            }
        }

        // The upper side of the first beam, when it has risen so far. The line misses one that is higher or lower.
        private MarkSight Beam(float height = 0f) =>
            stage.See(new Vector3(90f, 0.2f, height + 1f), new Vector3(0f, 80f, 60f));

        // The upper end of the shape on the third spot, from above and beside the beam that leads there.
        private MarkSight Shape(float height = 0f) =>
            stage.See(THIRD + new Vector3(0.3f, 0.2f, 15f - height), new Vector3(100f, 0f, 100f));

        [Test]
        public void ABeamHasThreeSides()
        {
            Click();
            MarkStage.Hold(Beam(), COLOR, ALPHA);
            var left = new Vector3(90f, 1f, 0.2f);
            MarkStage.Hold(stage.See(left, new Vector3(0f, 50f, 0f)), COLOR / 2f, ALPHA);
            MarkStage.Hold(stage.See(-left + new Vector3(180f, 0f, 0f), new Vector3(0f, -50f, 0f)), COLOR / 2f, ALPHA);
            MarkStage.HoldNothing(stage.See(new Vector3(90f, 0.2f, -1f), -ABOVE));
        }

        [TestCase(200.8f, 0f, true)]
        [TestCase(201.2f, 0f, false)]
        [TestCase(90f, 0.8f, true)]
        [TestCase(90f, 1.2f, false)]
        public void ItIsLongerByOneAndTwoWide(float x, float y, bool isThere)
        {
            Click();
            Assert.That(
                stage.See(new Vector3(x, y, 1f), ABOVE).Cover, Is.EqualTo(isThere ? ALPHA : 0f).Within(0.004f));
        }

        // The two spots are 161.55 apart, 150 of it on the level.
        [TestCase(162.3f, true)]
        [TestCase(162.8f, false)]
        public void ItGoesLevelAndAsFarAsTheSpotsAreApart(float y, bool isThere)
        {
            Click();
            MarkStage.Hold(stage.See(new Vector3(0.2f, y, 1f), new Vector3(0f, 30f, 60f)), COLOR, isThere ? ALPHA : 0f);
        }

        [Test]
        public void AWayThatOnlyLeadsBackHasNone()
        {
            Click();
            MarkStage.HoldNothing(stage.See(new Vector3(-90f, 0.2f, 1f), ABOVE));
        }

        [TestCase(0.5, 0.507)]
        [TestCase(2.0955, 0.0)]
        [TestCase(5.237, 1.0)]
        public void ItsColourGoesToGreenAndBack(double seconds, double other)
        {
            Click();
            stage.Wait(seconds);
            MarkSight seen = Beam();
            Assert.That(seen.Color.X, Is.EqualTo(ALPHA * other).Within(0.002));
            Assert.That(seen.Color.Y, Is.EqualTo(ALPHA).Within(0.002));
            Assert.That(seen.Color.Z, Is.EqualTo(ALPHA * other).Within(0.002));
        }

        [Test]
        public void AShapeStandsOnEverySpotThatNobodyHas()
        {
            Click();
            MarkStage.Hold(Shape(), WHITE * 0.3f, 1f);
            MarkStage.Hold(stage.See(new Vector3(-200.3f, 0.2f, 15f), ABOVE), WHITE * 0.3f, 1f);
            MarkStage.HoldNothing(stage.See(new Vector3(0.3f, -1.5f, 15f), ABOVE));
        }

        [Test]
        public void ASpotIsNotFreeWhereSomebodyLies()
        {
            stage.Nib.Spot = stage.Battle.Spots[2];
            stage.Nib.Member.Health = 0f;
            Click();
            MarkStage.HoldNothing(Shape());
        }

        [TestCase(2f, 0.2f, 10f, 1f, 0f, 0f, 0.8f)]
        [TestCase(0.2f, 2f, 10f, 0f, 1f, 0f, 0.9f)]
        [TestCase(-2f, 0.2f, 10f, -1f, 0f, 0f, 0.6f)]
        [TestCase(0.2f, -2f, 10f, 0f, -1f, 0f, 0.4f)]
        [TestCase(2.5f, 0.2f, 2.5f, 1f, 0f, 0f, 0.8f)]
        [TestCase(3.5f, 0.2f, 5f, 1f, 0f, 1f, 0.3f)]
        public void ItStandsOnItsTip(float x, float y, float z, float eyeX, float eyeY, float eyeZ, float shade)
        {
            Click();
            MarkStage.Hold(
                stage.See(THIRD + new Vector3(x, y, z), new Vector3(eyeX, eyeY, eyeZ) * 80f), WHITE * shade, 1f);
        }

        // From below the line goes into the head at its side to −y, and on to the side of the stem to −x.
        [Test]
        public void ItsStemShinesThroughItsHead()
        {
            Click();
            MarkSight seen = stage.See(
                THIRD + new Vector3(-3f, -3.5f, 3.5f), new Vector3(-1f, -2.5f, -4.5f) * 20f);
            MarkStage.Hold(seen, WHITE * 0.6f, 1f);
        }

        // −32, then 0.8 of it in each frame. The beams come from below and the shapes from above.
        [TestCase(1, -25.6f)]
        [TestCase(5, -10.48576f)]
        [TestCase(15, -1.125900f)]
        public void WithAClickItRises(int frames, float height)
        {
            float share = (height + 32f) / 32f;
            Click(frames - 1);
            MarkStage.Hold(Shape(height), WHITE * 0.3f, share);
            Prepare();
            Click(frames - 1);
            MarkStage.Hold(Beam(height), COLOR, ALPHA * share);
        }

        [TestCase(Phase.Opening)]
        [TestCase(Phase.Closing)]
        public void ItRisesOnlyWhileMarksAreThere(Phase phase)
        {
            stage.Battle.Phase = phase;
            Click();
            stage.Battle.Phase = Phase.Fighting;
            MarkStage.Hold(Shape(-25.6f), WHITE * 0.3f, 0.2f);
        }

        [Test]
        public void InTheSixteenthFrameItIsThere()
        {
            Click(FRAMES_TO_RISE - 1);
            MarkSight seen = Shape();
            Assert.That(seen.Cover, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void EachClickLetsItRiseAnew()
        {
            Click();
            stage.Battle.StepClicks++;
            MarkStage.Hold(Shape(-25.6f), WHITE * 0.3f, 0.2f);
        }

        [Test]
        public void WithoutAClickThereIsNone()
        {
            stage.Marks.IsNetShown = true;
            stage.Settle();
            MarkStage.HoldNothing(Shape(-32f));
            MarkStage.HoldNothing(Beam(-32f));
        }

        [Test]
        public void AfterAClickItCanBeSeenWithoutAStepToo()
        {
            stage.Choice.Who = stage.Oda;
            stage.Battle.IsStepping = false;
            Click();
            MarkStage.HoldNothing(Shape());
            Assert.That(stage.Marks.IsNetShown, Is.False);
            stage.Marks.IsNetShown = true;
            MarkStage.Hold(Shape(), WHITE * 0.3f, 1f);
            MarkStage.Hold(Beam(), COLOR, ALPHA);
        }

        [Test]
        public void WhenTheChoosingBeginsAnewItIsGone()
        {
            Click();
            stage.Battle.StepClicks = 0;
            stage.Settle();
            MarkStage.HoldNothing(Shape());
            MarkStage.HoldNothing(Shape(-32f));
        }

        [Test]
        public void InAnotherBattleItRisesAnewWithTheSameCount()
        {
            Click();
            stage.BeginAnother();
            stage.Battle.IsStepping = true;
            stage.Battle.StepClicks = 1;
            MarkStage.Hold(Shape(-25.6f), WHITE * 0.3f, 0.2f);
        }

        [Test]
        public void InAnotherBattleItIsGoneUntilTheFirstClick()
        {
            stage.Marks.IsNetShown = true;
            Click();
            stage.BeginAnother();
            MarkStage.HoldNothing(Shape());
            MarkStage.HoldNothing(Shape(-32f));
        }

        // The line comes through the first beam from above and goes on through the ring under it.
        [Test]
        public void ItLiesOverTheMarks()
        {
            stage.Gnaw.Body.PutAt(new Vector3(65f, -5f, -30f), Vector3.Zero);
            stage.Choice.Who = stage.Oda;
            stage.Choice.AtIcon(0);
            Click();
            MarkSight seen = stage.See(
                new Vector3(60f + MarkStage.TO_SIDE, 0f, -19f), new Vector3(40f, 0f, 60f));
            float alpha = MarkStage.ALPHA * 0.75f;
            Assert.That(seen.Color.X, Is.GreaterThan(0.2f), seen.ToString());
            Assert.That(
                seen.Color.Y, Is.EqualTo(ALPHA).Within(0.001f), $"The beam is over it, and not {alpha} of red.");
        }

        // From above the line meets the end of the first spot's shape, and under it the beam between the two others.
        [Test]
        public void EachSpotHasItsShapeBeforeTheNextOneHasItsBeams()
        {
            stage = new MarkStage();
            stage.Lay(new Vector3(0f, 0f, -5f));
            stage.Lay(new Vector3(-100f, 0f, 0f), 3);
            stage.Lay(new Vector3(100f, 0f, 0f));
            stage.Battle.IsStepping = true;
            Click();
            MarkSight seen = stage.See(new Vector3(0.3f, 0.2f, 10f), ABOVE);
            MarkStage.Hold(seen, WHITE * 0.3f * (1f - ALPHA) + COLOR * ALPHA, 1f);
        }

        [TestCase(Phase.Opening)]
        [TestCase(Phase.Closing)]
        public void ItIsNotThereBeforeAndBehindTheFight(Phase phase)
        {
            Click();
            stage.Battle.Phase = phase;
            MarkStage.HoldNothing(Shape());
        }
    }
}

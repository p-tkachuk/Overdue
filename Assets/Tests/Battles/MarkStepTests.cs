using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>
    /// The arrows to a spot and the ring round it. Oda stands on the first one, and can step to the second.
    /// </summary>
    public class MarkStepTests
    {
        private static readonly Vector3 GREEN = new Vector3(0f, 1f, 0f);
        private static readonly Vector3 GOAL = new Vector3(300f, 0f, 40f);
        private static readonly Vector3 ABOVE = new Vector3(0f, 0f, 100f);

        // Of the arrow that is the third at the beginning and has come far: its share of the way.
        private const float FAR = 0.8960215f;

        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Choice.Who = stage.Oda;
            stage.Oda.Spot = stage.Lay(Vector3.Zero);
            stage.Battle.AimedSpot = stage.Lay(GOAL);
            stage.Choice.Aimed = Aimed.Open;
        }

        private static double Sine(double share) => Math.Sin(share * Math.PI / 2.0);

        private static float Alpha(double share) => (float)Math.Sin(share * Math.PI);

        // The tip of an arrow, on a way that is as long as the spots are apart and as high as the first one.
        private static Vector3 Tip(double share) => new Vector3((float)share * GOAL.Length(), 0f, 0f);

        [TestCase(1, 0.0)]
        [TestCase(2, 0.0)]
        [TestCase(3, 0.0)]
        [TestCase(4, 0.0)]
        [TestCase(0, 0.3)]
        [TestCase(2, 0.3)]
        [TestCase(5, 0.9)]
        public void SixArrowsAreOnTheirWay(int arrow, double seconds)
        {
            stage.Wait(seconds);
            double share = Sine(Sine((arrow / 6.0 + seconds / 2.0) % 1.0));
            MarkStage.Hold(
                stage.See(Tip(share) + new Vector3(-6f, 0f, 1.2f), ABOVE), GREEN * 0.8f, Alpha(share));
        }

        [TestCase(-6f, 0f, 1.2f, 0f, 0f, 1f, 0.8f)]
        [TestCase(-6f, 0f, -1.2f, 0f, 0f, -1f, 0.6f)]
        [TestCase(-6f, 1.2f, 0f, 0f, 1f, 0f, 0.9f)]
        [TestCase(-6f, -1.2f, 0f, 0f, -1f, 0f, 0.4f)]
        [TestCase(-1.5f, 0.2f, 1.5f, 0f, 0f, 1f, 0.8f)]
        [TestCase(-1.5f, 0.2f, -1.5f, 0f, 0f, -1f, 0.6f)]
        [TestCase(-1.5f, 1.5f, 0.2f, 0f, 1f, 0f, 0.9f)]
        [TestCase(-1.5f, -1.5f, 0.2f, 0f, -1f, 0f, 0.4f)]
        [TestCase(-3f, 0.2f, 2.1f, -1f, 0f, 1f, 0.3f)]
        [TestCase(-9f, 0.2f, 0f, -1f, 0f, 1f, 0.3f)]
        public void EachSideOfAnArrowHasItsShade(
            float x, float y, float z, float eyeX, float eyeY, float eyeZ, float shade) => MarkStage.Hold(
            stage.See(Tip(FAR) + new Vector3(x, y, z), new Vector3(eyeX, eyeY, eyeZ) * 80f), GREEN * shade, Alpha(FAR));

        [TestCase(-8.8f, 0f, true)]
        [TestCase(-9.2f, 0f, false)]
        [TestCase(-2.8f, 2.7f, true)]
        [TestCase(-3.2f, 2.7f, false)]
        [TestCase(-2f, 1.8f, true)]
        [TestCase(-2f, 2.2f, false)]
        [TestCase(0.3f, 0f, false)]
        public void ItIsNineLongAndSixWide(float x, float y, bool isThere)
        {
            float cover = stage.See(Tip(FAR) + new Vector3(x, y, 0f), ABOVE).Cover;
            Assert.That(cover, Is.EqualTo(isThere ? Alpha(FAR) : 0f).Within(0.006f));
        }

        // The way goes to −y, so its left is +x.
        [Test]
        public void ItPointsAlongTheWay()
        {
            stage.Battle.AimedSpot = stage.Lay(new Vector3(0f, -200f, 0f));
            Vector3 place = new Vector3(1.2f, 6f - FAR * 200f, 0f);
            MarkStage.Hold(stage.See(place, new Vector3(100f, 0f, 0f)), GREEN * 0.9f, Alpha(FAR));
        }

        // After 100 seconds it is turned by 48.4 degrees. The edge between its upper and its left side is 0.1 to the
        // right then.
        [TestCase(100.0, 0f, 0.9f)]
        [TestCase(100.0, -0.03f, 0.9f)]
        [TestCase(100.0, -0.17f, 0.8f)]
        [TestCase(1100.0, -0.03f, 0.9f)]
        [TestCase(1100.0, -0.17f, 0.8f)]
        public void ItIsTurnedAboutTheWay(double seconds, float y, float shade)
        {
            stage.Wait(seconds);
            MarkSight seen = stage.See(Tip(FAR) + new Vector3(-6f, y, 0f), ABOVE);
            Assert.That(seen.Color.Y, Is.EqualTo(shade * Alpha(FAR)).Within(0.01f));
        }

        // From here the eye is 150 from the middle of the ring, which has a radius of 0.13576 of that. No arrow is on
        // the line.
        private MarkSight SeeRing(double degrees, float up, float times = 1f)
        {
            Vector3 middle = GOAL + new Vector3(0f, 0f, 5f);
            Vector3 eye = MarkStage.Off(middle, 99.0, 90f * times, 120f * times);
            Vector3 place = MarkStage.Off(middle, degrees, 0.1357645f * 150f * 0.9876883f * times, up);
            return stage.See(place, eye - place);
        }

        [Test]
        public void ARingIsRoundTheSpot()
        {
            MarkStage.Hold(SeeRing(99.0, 1f), GREEN, 0.8f * 0.75f);
            MarkStage.Hold(SeeRing(279.0, 1f), GREEN * 0.625f, 0.8f * 0.75f);
            MarkStage.HoldNothing(SeeRing(99.0, 4.3f));
        }

        [TestCase(0.5f)]
        [TestCase(3f)]
        public void FromFartherAwayItIsLarger(float times) =>
            MarkStage.Hold(SeeRing(99.0, 1f, times), GREEN, 0.8f * 0.75f);

        [Test]
        public void ItDoesNotComeAndGo()
        {
            stage.Wait(0.3141593);
            MarkStage.Hold(SeeRing(99.0, 1f), GREEN, 0.8f * 0.75f);
        }

        [Test]
        public void ThereIsNothingWhileNobodyIsAsked()
        {
            stage.Choice.Who = null;
            stage.Frame();
            Assert.That(stage.Shown.Patches, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnAimAtSomebodyCountsFirst(bool isAtIcon)
        {
            if (isAtIcon)
            {
                stage.Choice.AtIcon(0);
            }
            else
            {
                stage.Choice.AtFace(1);
            }

            stage.Settle();
            MarkStage.HoldNothing(SeeRing(99.0, 1f));
            MarkStage.HoldNothing(stage.See(Tip(FAR) + new Vector3(-6f, 0f, 1.2f), ABOVE));
        }
    }
}

using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    public class MarkCrossTests
    {
        private static readonly Vector3 RED = new Vector3(1f, 0f, 0f);

        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Choice.Who = stage.Oda;
            stage.Choice.AtIcon(0, Aimed.Refused);
            stage.Settle();
        }

        // A wall goes from the middle to an angle; it is looked at from the angle at which the eye is.
        private MarkSight See(double wall, double eye, float far, float up) => stage.See(
            MarkStage.Off(MarkStage.Middle(stage.Gnaw), wall, far, up), MarkStage.Off(Vector3.Zero, eye, 40f, 90f));

        [TestCase(45.0, -45.0)]
        [TestCase(225.0, -45.0)]
        [TestCase(135.0, 225.0)]
        [TestCase(-45.0, 225.0)]
        public void FromOneSideAWallIsDarkerInTheMiddle(double wall, double eye)
        {
            MarkStage.Hold(See(wall, eye, 30f, 1f), RED * 0.625f, MarkStage.ALPHA * 0.75f);
            MarkStage.Hold(See(wall, eye, 30f, -3f), RED * 0.875f, MarkStage.ALPHA * 0.25f);
        }

        [TestCase(45.0, 135.0)]
        [TestCase(225.0, 135.0)]
        [TestCase(135.0, 45.0)]
        [TestCase(-45.0, 45.0)]
        public void FromTheOtherSideItIsInOneColour(double wall, double eye)
        {
            MarkStage.Hold(See(wall, eye, 30f, 1f), RED, MarkStage.ALPHA * 0.75f);
            MarkStage.Hold(See(wall, eye, 30f, -3f), RED, MarkStage.ALPHA * 0.25f);
        }

        // The line goes along +x through the wall at 135 degrees, which is the darker one from there, and then through
        // the one at 45. Each covers 0.225 at this height.
        [Test]
        public void TheDarkerSidesComeFirst()
        {
            MarkSight seen = stage.See(
                MarkStage.Middle(stage.Gnaw) + new Vector3(0f, 10f, 1f), new Vector3(-60f, 0f, 0f));
            const float ONE = MarkStage.ALPHA * 0.75f;
            const float BOTH = ONE + ONE * (1f - ONE);
            MarkStage.Hold(seen, RED * ((ONE + 0.625f * ONE * (1f - ONE)) / BOTH), BOTH);
        }

        // It goes to the corners of a square whose sides are 40 from the middle, so to 56.57.
        [TestCase(55.5f, 0.5f)]
        [TestCase(57.5f, 0f)]
        public void ItsWallsGoToTheCornersOfASquare(float far, float share)
        {
            MarkStage.Hold(See(45.0, 135.0, far, 2f), RED, MarkStage.ALPHA * share);
            MarkStage.Hold(See(-45.0, 45.0, far, -2f), RED, MarkStage.ALPHA * share);
        }

        // The wall at 45 degrees has turned to 90, and is still darker from its right.
        [Test]
        public void ItTurnsToTheLeftByAHundredDegreesInASecond()
        {
            stage.Wait(0.45);
            float alpha = (float)(0.5 - 0.2 * Math.Cos(4.5));
            MarkStage.Hold(See(90.0, 0.0, 30f, 2f), RED * 0.75f, alpha * 0.5f);
            MarkStage.Hold(See(90.0, 180.0, 30f, 2f), RED, alpha * 0.5f);
        }

        [TestCase(Aimed.Refused)]
        [TestCase(Aimed.TooFar)]
        [TestCase(Aimed.NotClear)]
        public void ItIsThereWhateverTheReason(Aimed reason)
        {
            stage.Choice.Aimed = reason;
            MarkStage.Hold(See(45.0, 135.0, 30f, 2f), RED, MarkStage.ALPHA * 0.5f);
            stage.Choice.AtFace(1, reason);
            stage.Settle();
            Vector3 middle = MarkStage.Middle(stage.Vex);
            MarkStage.Hold(
                stage.See(MarkStage.Off(middle, 45.0, 30f, 2f), MarkStage.Off(Vector3.Zero, 135.0, 40f, 90f)), RED,
                MarkStage.ALPHA * 0.5f);
        }

        [Test]
        public void ThenThereIsNoRing()
        {
            Vector3 middle = MarkStage.Middle(stage.Gnaw);
            MarkStage.HoldNothing(stage.SeeOutside(middle, 9.0, MarkStage.TO_SIDE, 2f));
        }
    }
}

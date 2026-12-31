using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Ways and angles, and where things show in the picture.</summary>
    public sealed class AimPictureTests
    {
        private const double NEAR = 0.01;
        private const double UNTOUCHED = 77.0;

        private static readonly Vector3 CUBE = new Vector3(20f);

        private AimStage stage;

        [SetUp]
        public void SetUp() => stage = new AimStage();

        [TestCase(0f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, 0f, 1f)]
        [TestCase(0f, 90f, 0f, 0f, 1f, 0f, 1f, 0f, 0f, 0f, 0f, 1f)]
        [TestCase(90f, 0f, 0f, 0f, 0f, -1f, 0f, -1f, 0f, 1f, 0f, 0f)]
        [TestCase(0f, 0f, 90f, 1f, 0f, 0f, 0f, 0f, -1f, 0f, -1f, 0f)]
        [TestCase(30f, 60f, 20f, 0.4330f, 0.75f, -0.5f, 0.7283f, -0.6179f, -0.2962f, 0.5311f, 0.2359f, 0.8138f)]
        public void HisWaysAreAheadRightAndUp(
            float pitch, float yaw, float roll, float aheadX, float aheadY, float aheadZ, float rightX, float rightY,
            float rightZ, float upX, float upY, float upZ)
        {
            stage.Hero.PutAt(new Vector3(5f, 6f, 7f), new Vector3(pitch, yaw, roll));

            stage.Say("AI_GetFRU hero fx fy fz rx ry rz ux uy uz");

            AimStage.Near(stage.Three("fx", "fy", "fz"), new Vector3(aheadX, aheadY, aheadZ), 0.001f);
            AimStage.Near(stage.Three("rx", "ry", "rz"), new Vector3(rightX, rightY, rightZ), 0.001f);
            AimStage.Near(stage.Three("ux", "uy", "uz"), new Vector3(upX, upY, upZ), 0.001f);
        }

        [Test]
        public void TheEyeSaysWhereItLooks()
        {
            stage.See(new Vector3(1f, 2f, 3f), new Vector3(30f, 60f, 20f));

            stage.Say("AI_GetViewForward x y z", "AI_GetViewAngles yaw pitch roll");

            AimStage.Near(stage.Three("x", "y", "z"), new Vector3(0.4330f, 0.75f, -0.5f), 0.001f);
            AimStage.Near(stage.Three("pitch", "yaw", "roll"), new Vector3(30f, 60f, 20f), 0.001f);
        }

        // The rise and the yaw of the way, in degrees; then the angles.
        [TestCase(0.0, 0.0, 0.0, 0.0)]
        [TestCase(0.0, 100.7, 0.0, 100.0)]
        [TestCase(0.0, -30.5, 0.0, 330.0)]
        [TestCase(0.0, -0.5, 0.0, 0.0)]
        [TestCase(30.5, 10.5, -30.0, 10.0)]
        [TestCase(-30.5, -170.5, -330.0, 190.0)]
        [TestCase(-0.5, 0.0, 0.0, 0.0)]
        public void AWayHasAnglesInWholeDegrees(double rise, double toTheLeft, double pitch, double yaw)
        {
            const double DEGREE = Math.PI / 180.0;
            double level = 40.0 * Math.Cos(rise * DEGREE);
            stage.Story.Variables.Set("x", level * Math.Cos(toTheLeft * DEGREE));
            stage.Story.Variables.Set("y", level * Math.Sin(toTheLeft * DEGREE));
            stage.Story.Variables.Set("z", 40.0 * Math.Sin(rise * DEGREE));
            stage.Story.Variables.Set("roll", UNTOUCHED);

            stage.Say("VecToAngles x y z pitch yaw roll");

            AimStage.Near(stage.Three("pitch", "yaw", "roll"), new Vector3((float)pitch, (float)yaw, 0f));
        }

        [TestCase("0 0 3", -90.0)]
        [TestCase("0 0 -3", -270.0)]
        [TestCase("0 0 0", -270.0)]
        public void AWayUpOrDownHasNoYaw(string way, double pitch)
        {
            stage.Say($"VecToAngles {way} pitch yaw roll");

            AimStage.Near(stage.Three("pitch", "yaw", "roll"), new Vector3((float)pitch, 0f, 0f));
        }

        // The place is ahead, to the right and up from the eye.
        [TestCase(90f, 100f, 0f, 0f, 320.0, 240.0)]
        [TestCase(90f, 100f, 50f, 25f, 480.0, 160.0)]
        [TestCase(90f, 100f, -50f, -25f, 160.0, 320.0)]
        [TestCase(60f, 100f, 50f, 25f, 597.128, 101.436)]
        [TestCase(90f, 100f, 200f, 0f, 960.0, 240.0)]
        public void APlaceShowsWhereTheEyeHasIt(
            float fieldOfView, float ahead, float right, float up, double x, double y)
        {
            var eye = new Vector3(100f, 200f, 300f);
            stage.See(eye, new Vector3(0f, 90f, 0f), fieldOfView);
            stage.Hero.PutAt(eye + new Vector3(right, ahead, up), Vector3.Zero);

            stage.Say("AI_GetScreenXY hero x y shows");

            Assert.That(stage.Number("shows"), Is.EqualTo(1.0));
            Assert.That(stage.Number("x"), Is.EqualTo(x).Within(NEAR));
            Assert.That(stage.Number("y"), Is.EqualTo(y).Within(NEAR));
        }

        [Test]
        public void TheEyeCanLeanToTheSide()
        {
            stage.See(Vector3.Zero, new Vector3(0f, 0f, 90f));
            stage.Hero.PutAt(new Vector3(100f, 0f, 50f), Vector3.Zero);

            stage.Say("AI_GetScreenXY hero x y shows");

            Assert.That(stage.Number("x"), Is.EqualTo(160.0).Within(NEAR));
            Assert.That(stage.Number("y"), Is.EqualTo(240.0).Within(NEAR));
        }

        [TestCase(90f, 2.01f, true)]
        [TestCase(90f, 1.99f, false)]
        [TestCase(60f, 3.01f, true)]
        [TestCase(60f, 2.99f, false)]
        [TestCase(90f, -100f, false)]
        public void WhatIsBehindOrTooNearDoesNotShow(float fieldOfView, float ahead, bool shows)
        {
            stage.See(Vector3.Zero, Vector3.Zero, fieldOfView);
            stage.Hero.PutAt(new Vector3(ahead, 0f, 0f), Vector3.Zero);
            foreach (string name in new[] { "x", "y", "shows", "x2", "y2", "radius", "shows2", "far" })
            {
                stage.Story.Variables.Set(name, UNTOUCHED);
            }

            stage.Say("AI_GetScreenXY hero x y shows", "AI_GetScreenSphere hero x2 y2 radius shows2 far");

            Assert.That(stage.Number("shows"), Is.EqualTo(shows ? 1.0 : 0.0));
            Assert.That(stage.Number("x"), Is.EqualTo(shows ? 320.0 : UNTOUCHED).Within(NEAR));
            Assert.That(stage.Number("y"), Is.EqualTo(shows ? 240.0 : UNTOUCHED).Within(NEAR));
            Assert.That(stage.Number("shows2"), Is.EqualTo(shows ? 1.0 : 0.0));
            foreach (string name in new[] { "x2", "y2", "radius", "far" })
            {
                Assert.That(stage.Number(name), shows ? Is.Not.EqualTo(UNTOUCHED) : Is.EqualTo(UNTOUCHED), name);
            }
        }

        [Test]
        public void OneWhomADialogMovesIsWhereHeIsDrawnToo()
        {
            stage.Hero.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);
            stage.Level.Ticks++;
            stage.Hero.GlideTo(new Vector3(100f, -40f, 0f), Vector3.Zero);
            stage.Clock.Advance(0.025f, false, false);

            stage.Say("AI_GetScreenXY hero x y shows");
            Assert.That(stage.Number("x"), Is.EqualTo(320.0).Within(NEAR));

            stage.Level.Ticks++;
            stage.Say("AI_GetScreenXY hero x y shows");
            Assert.That(stage.Number("x"), Is.EqualTo(320.0 + 32.0).Within(NEAR));
        }

        [Test]
        public void HeIsWhereHeIsDrawnBetweenTwoTicks()
        {
            stage.Hero.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);
            stage.Level.Ticks++;
            stage.Hero.MoveTo(new Vector3(100f, -40f, 0f), Vector3.Zero);
            stage.Clock.Advance(0.025f, false, false);

            stage.Say("AI_GetScreenXY hero x y shows", "AI_GetScreenSphere hero x2 y2 radius shows2 far");

            Assert.That(stage.Number("x"), Is.EqualTo(320.0 + 32.0).Within(NEAR));
            Assert.That(stage.Number("x2"), Is.EqualTo(320.0 + 32.0).Within(NEAR));
            Assert.That(stage.Number("far"), Is.EqualTo(10100.0).Within(1.0));
        }

        [Test]
        public void TheBallIsRoundTheMiddleOfHisBox()
        {
            Entity ship = stage.AddCrate("ship", new Vector3(100f, 0f, 0f));
            ship.Lowest = new Vector3(-10f, -20f, 0f);
            ship.Highest = new Vector3(10f, 20f, 60f);

            stage.Say("AI_GetScreenSphere ship x y radius shows far");

            Assert.That(stage.Number("shows"), Is.EqualTo(1.0));
            Assert.That(stage.Number("x"), Is.EqualTo(320.0).Within(NEAR));
            Assert.That(stage.Number("y"), Is.EqualTo(240.0 - 96.0).Within(NEAR));
            Assert.That(stage.Number("radius"), Is.EqualTo(64.0).Within(NEAR));
            Assert.That(stage.Number("far"), Is.EqualTo(10900.0).Within(1.0));
        }

        [Test]
        public void ItsRadiusIsMeasuredAsTheEyeStands()
        {
            stage.AddCrate("ship", new Vector3(0f, 0f, -100f));
            stage.See(Vector3.Zero, new Vector3(90f, 0f, 45f));

            stage.Say("AI_GetScreenSphere ship x y radius shows");

            Assert.That(stage.Number("shows"), Is.EqualTo(1.0));
            Assert.That(stage.Number("radius"), Is.EqualTo(32.0).Within(NEAR));
        }

        [TestCase(320f, 240f, 100f, 0f, 0f)]
        [TestCase(480f, 160f, 100f, -50f, 25f)]
        [TestCase(0f, 480f, 100f, 100f, -75f)]
        public void HeIsPutUnderAPointOfThePicture(float x, float y, float ahead, float toTheLeft, float up)
        {
            Entity mark = stage.Add("mark", "mark", Nature.Thing, new Vector3(9f, 9f, 9f), CUBE);
            mark.PutAt(mark.Place, new Vector3(10f, 20f, 30f));
            stage.Story.Variables.Set("hits", UNTOUCHED);

            stage.Say(FormattableString.Invariant($"ProjectEntity mark {x} {y} {ahead} hits"));

            AimStage.Near(mark.Place, new Vector3(ahead, toTheLeft, up));
            Assert.That(mark.PlaceBefore, Is.EqualTo(mark.Place));
            Assert.That(mark.Angles, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Number("hits"), Is.EqualTo(0.0));
        }

        [Test]
        public void APointOfThePictureGoesByTheAngleOfView()
        {
            stage.See(new Vector3(10f, 0f, 0f), new Vector3(0f, 90f, 0f), 60f);
            Entity mark = stage.AddCrate("mark", Vector3.Zero);

            stage.Say("ProjectEntity mark 640 0 100 hits");

            AimStage.Near(mark.Place, new Vector3(10f + 57.735f, 100f, 43.301f));
        }

        // Which way the side faces, and the angles then.
        [TestCase(-0.8f, 0.6f, 0f, 0f, 143f)]
        [TestCase(-0.48f, 0.36f, 0.8f, -53f, 143f)]
        [TestCase(-0.48f, -0.36f, -0.8f, -307f, 217f)]
        public void ASideStopsHimAndTurnsHimOut(float x, float y, float z, float pitch, float yaw)
        {
            var normal = new Vector3(x, y, z);
            stage.Space.AddWall(normal, -60f);
            Entity mark = stage.AddCrate("mark", Vector3.Zero);

            stage.Say("ProjectEntity mark 320 240 1000 hits");

            float stop = (60f - AimSpace.OFF) / -x;
            AimStage.Near(mark.Place, new Vector3(stop, 0f, 0f) + normal);
            AimStage.Near(mark.Angles, new Vector3(pitch, yaw, 0f));
            Assert.That(mark.PlaceBefore, Is.EqualTo(mark.Place));
            Assert.That(stage.Number("hits"), Is.EqualTo(1.0));
        }

        [Test]
        public void OnTheGroundHeLooksUp()
        {
            // Straight below, where the ground is one unit under the mark.
            stage.See(Vector3.Zero, new Vector3(90f, 0f, 0f));
            stage.Space.AddWall(Vector3.UnitZ, -60f);
            Entity mark = stage.AddCrate("mark", Vector3.Zero);

            stage.Say("ProjectEntity mark 320 240 1000 hits");

            AimStage.Near(mark.Place, new Vector3(0f, 0f, -59f + AimSpace.OFF));
            AimStage.Near(mark.Angles, new Vector3(-90f, 0f, 0f));
        }
    }
}

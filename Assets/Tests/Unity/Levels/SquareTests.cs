using System;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// The square that is in no file: spec.md, 8. It stands 50 units ahead and is made five times as large, so that it is
    /// 100 units wide, just as wide as the picture there.
    /// </summary>
    public sealed class SquareTests
    {
        private const float SCALE = 5f;

        // A pixel is 0.625 units there, and an eighth of a unit of the square.
        private const double PIXEL = 0.125;

        private DrawnLevel level;
        private Entity square;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            square = AddSquare(50, SCALE);
            square.Look.SquareColor = new Vector3(0.8f, 0.4f, 0.2f);
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ItHasItsColourWithinAndFadesAtItsRim()
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 204, 102, 51);
            DrawnLevel.AssertColor(AcrossAt(7.8), 204, 102, 51);
            DrawnLevel.AssertColor(AcrossAt(-7.8), 204, 102, 51);
            DrawnLevel.AssertColor(AcrossAt(9), 102, 51, 25.5, 10);
            DrawnLevel.AssertColor(AcrossAt(-9.5), 51, 25.5, 13, 10);
            Assert.That((int)AcrossAt(9.95).r, Is.LessThan(20));
        }

        [Test]
        public void ItIsBlackUntilItHasAColour()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("grey", 100, 100, 100)), DrawnLevel.Wall(100));
            square.Look.SquareColor = default;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
            DrawnLevel.AssertColor(AcrossAt(9), 50, 50, 50, 5);
            square.Look.SquareColor = Vector3.UnitY;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 255, 0);
        }

        [Test]
        public void ItIsSeenOnlyFromWhereItFaces()
        {
            square.PutAt(square.Place, Vector3.Zero);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        [Test]
        public void ItIsMovedAsOtherThingsAre()
        {
            square.Look.Scale = new Vector3(1, 2, 1);
            level.Level.Ticks = 1;
            square.MoveTo(new Vector3(50, 50, 0), square.Angles);
            square.Look.Offset = new Vector3(0, -5, 0);
            level.Draw(0.5f);

            // Its middle is at 20 to the left of 50 now, and it reaches 16 to each side with its full colour.
            Assert.That(level.At(0.5 - 20 / 100.0, 0.5).r, Is.EqualTo(204).Within(3));
            Assert.That(level.At(0.5 - 34 / 100.0, 0.5).r, Is.EqualTo(204).Within(3));
            Assert.That(level.At(0.5 - 6 / 100.0, 0.5).r, Is.EqualTo(204).Within(3));
            Assert.That(level.At(0.5 - 42 / 100.0, 0.5).r, Is.Zero);
            Assert.That(level.At(0.5 - 20 / 100.0, 0.5 - 7 / 75.0).r, Is.EqualTo(204).Within(3));
            Assert.That(level.At(0.5 - 20 / 100.0, 0.5 - 11 / 75.0).r, Is.Zero);
        }

        [Test]
        public void ItCoversWhatIsSolidAndIsHiddenByWhatIsNearer()
        {
            level.AddThing(MadeUpModel.Showing(level.Paint("green", 0, 200, 0)), new Vector3(60, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 204, 102, 51, about: "behind it");
            level.AddThing(MadeUpModel.Showing("green"), new Vector3(40, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0, about: "before it");
        }

        [Test]
        public void ItComesBeforeWhatIsSortedAndHidesItWhereItIsBehind()
        {
            level.Paint("glass", 0, 0, 200, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(100));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 204, 102, 51, about: "behind it");
            DrawnLevel.AssertColor(AcrossAt(9), 102, 51, 25.5, 10, "behind its rim");
            level.Map.Unseen.Add(0);
            level.AddThing(new MadeUpModel().Add(new Skin(
                new[] { new Pass("glass", Blend.Mixes, writesDepth: false) }, true)), new Vector3(40, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 102, 51, 125, about: "before it");
        }

        [Test]
        public void TheNearerOfTwoCoversTheOther()
        {
            Entity nearer = AddSquare(45, SCALE);
            nearer.Look.SquareColor = Vector3.UnitZ;
            Entity farther = AddSquare(55, SCALE);
            farther.Look.SquareColor = Vector3.UnitY;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 255);
        }

        [Test]
        public void TheSightIsNotAskedForIt()
        {
            level.Map.SeesBox = (lowest, highest) => false;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 204, 102, 51);
            square.Look.IsHidden = true;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        [Test]
        public void ItHasTheFogAndNothingElseOfAThing()
        {
            square.Look.Lighting = new Lighting(Lighting.BY_COLOR, new Vector3(0.1f), null);
            square.Look.Blend = Blend.Adds;
            square.Look.Alpha = 0f;
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            level.Draw();
            double kept = Math.Exp(-0.5);
            DrawnLevel.AssertColor(level.Middle, 204 * kept, 102 * kept, 51 * kept + 255 * (1 - kept));
        }

        [Test]
        public void NobodyIsAskedForItsModel()
        {
            level.Draw();
            Assert.That(level.Models.Asked, Has.No.Member(Look.SQUARE));
            Assert.That(level.Models.AskedAhead, Has.No.Member(Look.SQUARE));
        }

        private Entity AddSquare(float ahead, float scale)
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("nothing"), new Vector3(ahead, 0, 0));
            thing.Look.Model = Look.SQUARE;
            thing.Look.Scale = new Vector3(scale);
            thing.PutAt(thing.Place, new Vector3(0, 180, 0));
            return thing;
        }

        // The colour so many units of the square to the right of its middle, at the middle of a pixel.
        private Color32 AcrossAt(double units) => level.At(80 + (int)Math.Floor(units / PIXEL), 60);
    }
}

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
    /// How a pass of a model looks: spec.md, 4. The thing stands 50 units ahead of the eye, where a pane of 40 by 30 takes
    /// up the middle of the picture: two fifths of its width and of its height.
    /// </summary>
    public sealed class ThingPassTests
    {
        private static readonly Vector3 PLACE = new Vector3(50, 0, 0);

        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("red", 200, 0, 0);
            level.Paint("green", 0, 200, 0);
            level.Paint("grey", 100, 100, 100);
        }

        [TearDown]
        public void End() => level.Dispose();

        // ---- What becomes of what is there

        [TestCase(Blend.Covers, 200, 100, 0)]
        [TestCase(Blend.Mixes, 100, 50, 50)]
        [TestCase(Blend.Adds, 100, 50, 100)]
        [TestCase(Blend.Multiplies, 0, 0, 0)]
        public void APassIsBlended(Blend blend, int red, int green, int blue)
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("blue", 0, 0, 100)), DrawnLevel.Wall(100));
            level.Paint("half", 200, 100, 0, 128);
            Show(new Pass("half", blend, writesDepth: false));
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }

        [Test]
        public void APassCanMultiplyWhatIsThere()
        {
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(100));
            level.Paint("tint", 255, 128, 0, 0);
            Show(new Pass("tint", Blend.Multiplies, writesDepth: false));
            DrawnLevel.AssertColor(level.Middle, 100, 50, 0);
        }

        [Test]
        public void WhatIsAddedGoesNoFurtherThanWhite()
        {
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(100));
            Show(new Pass("red", Blend.Adds));
            DrawnLevel.AssertColor(level.Middle, 255, 0, 0);
        }

        [TestCase(AlphaTest.None, true, true, true, true)]
        [TestCase(AlphaTest.AboveZero, false, true, true, true)]
        [TestCase(AlphaTest.HalfOrMore, false, false, true, true)]
        [TestCase(AlphaTest.BelowHalf, true, true, false, false)]
        public void PixelsAreLeftOutByTheirAlpha(AlphaTest test, bool first, bool second, bool third, bool fourth)
        {
            level.Pictures.Add("alphas", MadeUpPictures.Stripes(32,
                new Color32(255, 0, 0, 0), new Color32(255, 0, 0, 127), new Color32(255, 0, 0, 128),
                new Color32(255, 0, 0, 255)));
            Show(new Pass("alphas", alphaTest: test));
            bool[] isSeen = { first, second, third, fourth };
            for (int stripe = 0; stripe < isSeen.Length; stripe++)
            {
                Color32 color = level.At(0.3 + 0.4 * (stripe + 0.5) / isSeen.Length, 0.5);
                Assert.That((int)color.r, Is.EqualTo(isSeen[stripe] ? 255 : 0), $"stripe {stripe}");
            }
        }

        [Test]
        public void APixelThatIsLeftOutHidesNothing()
        {
            level.Paint("nothing", 255, 0, 0, 0);
            Entity thing = level.AddThing(
                MadeUpModel.With(new Pass("nothing", alphaTest: AlphaTest.HalfOrMore)), PLACE);
            level.AddThing(MadeUpModel.Showing("green"), thing.Place + new Vector3(10, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        // The picture's alpha says where the shine is seen, and the third pass fills in what the first left out.
        [TestCase(1)]
        [TestCase(4)]
        public void APictureCanTellByItsAlphaWhereItShines(int samples)
        {
            level.Dispose();
            level = new DrawnLevel(samples: samples);
            level.Pictures.Add("metal", MadeUpPictures.Stripes(
                16, new Color32(200, 0, 0, 255), new Color32(0, 0, 200, 0)));
            level.Paint("shine", 0, 100, 0);
            var skin = new Skin(new[]
            {
                new Pass("metal", alphaTest: AlphaTest.HalfOrMore),
                new Pass("shine", Blend.Adds, AlphaTest.AboveZero, DepthTest.Same, false, layout: Layout.Ball),
                new Pass("metal", depthTest: DepthTest.InFront),
            }, false);

            // Slanting, near and far, so that the depths have to be the same to the last.
            var model = new MadeUpModel().Add(skin);
            level.AddThing(model, new Vector3(50, 0, 0), new Vector3(20, 35, 10));
            level.AddThing(model, new Vector3(90, 40, 25), new Vector3(-40, 10, 70));
            level.Draw();
            int shining = level.Count(color => color.r > 150 && color.g > 90 && color.g < 110);
            int plain = level.Count(color => color.b > 150);
            Assert.That(shining, Is.GreaterThan(500));
            Assert.That(plain, Is.GreaterThan(500));
            Assert.That(level.Count(color => color.r > 150 && color.g < 80), Is.LessThan(20), "without a shine");
            Assert.That(level.Count(color => color.b > 150 && color.g > 20), Is.LessThan(20), "shines beside it");
        }

        [Test]
        public void InFrontMeansNotAtTheSameDepth()
        {
            Show(new Pass("red"), new Pass("green", depthTest: DepthTest.InFront));
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        [Test]
        public void NotBehindMeansAlsoAtTheSameDepth()
        {
            Show(new Pass("red"), new Pass("green"));
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        [Test]
        public void APassThatWritesNoDepthHidesNothing()
        {
            level.AddThing(MadeUpModel.With(new Pass("red", writesDepth: false)), PLACE);
            level.AddThing(MadeUpModel.Showing("green"), PLACE + new Vector3(10, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        // ---- From where it is seen

        [TestCase(Sides.Front, true, false)]
        [TestCase(Sides.Back, false, true)]
        [TestCase(Sides.Both, true, true)]
        public void ItIsSeenFromItsSides(Sides sides, bool fromFront, bool fromBack)
        {
            Entity thing = Show(new Pass("red", sides: sides));
            Assert.That(level.Middle.r > 0, Is.EqualTo(fromFront));
            thing.PutAt(PLACE, new Vector3(0, 180, 0));
            level.Draw();
            Assert.That(level.Middle.r > 0, Is.EqualTo(fromBack));
        }

        // ---- Light

        [Test]
        public void ItIsLitByWhereItStands()
        {
            level.Map.LightOn = place => place.X > 40 ? new Vector3(0.5f, 1f, 0.25f) : Vector3.One;
            Show(new Pass("grey"));
            DrawnLevel.AssertColor(level.Middle, 50, 100, 25);
            Assert.That(level.Lights.LastPlace, Is.EqualTo(PLACE));
        }

        [Test]
        public void ItIsLitByItsPlaceAlsoWhenItIsDrawnAside()
        {
            level.Map.LightOn = place => place.Y > 100 ? Vector3.One : new Vector3(0.5f);
            Entity thing = level.AddThing(MadeUpModel.With(new Pass("grey")), PLACE + new Vector3(0, 200, 0));
            thing.Look.Offset = new Vector3(0, -200, 0);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 100, 100);
        }

        [TestCase(PassLight.Whole, 90)]
        [TestCase(PassLight.WithoutLamp, 40)]
        [TestCase(PassLight.LampAlone, 50)]
        [TestCase(PassLight.None, 100)]
        [TestCase(PassLight.Own, 100)]
        public void EachPassTakesItsOwnLight(PassLight light, int expected)
        {
            level.Map.LightOn = place => new Vector3(0.4f);
            Entity thing = level.AddThing(MadeUpModel.With(new Pass("grey", light: light)), PLACE);
            thing.Look.Lighting = new Lighting(
                Lighting.BY_MAP, Vector3.Zero, new Lamp(new Vector3(0.5f), new Vector3(-1, 0, 0)));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, expected, expected, expected);
        }

        [Test]
        public void PassesOfOneSkinCanTakeDifferentLight()
        {
            level.Map.LightOn = place => new Vector3(0.5f);
            Show(new Pass("red"), new Pass("green", Blend.Adds, light: PassLight.None));
            DrawnLevel.AssertColor(level.Middle, 100, 200, 0);
        }

        [Test]
        public void OnePassTakesTheLampAndAnotherTheRest()
        {
            level.Map.LightOn = place => new Vector3(0.4f);
            Entity thing = level.AddThing(
                new MadeUpModel().Add(new Skin(
                    new[]
                    {
                        new Pass("red", light: PassLight.WithoutLamp),
                        new Pass("green", Blend.Adds, light: PassLight.LampAlone),
                    },
                    false)),
                PLACE);
            thing.Look.Lighting = new Lighting(
                Lighting.BY_MAP, Vector3.Zero, new Lamp(new Vector3(0.5f), new Vector3(-1, 0, 0)));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 80, 100, 0);
        }

        [Test]
        public void ACornersOwnColourTakesThePlaceOfTheLight()
        {
            level.Map.LightOn = place => new Vector3(0.2f);
            var skin = new Skin(new[] { new Pass("grey") }, false);
            level.AddThing(new MadeUpModel().Add(skin, colors: new Vector3?[]
            {
                new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 1, 0), new Vector3(1, 0, 0),
            }), PLACE);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.32, 0.5), 95, 5, 0, 5);
            DrawnLevel.AssertColor(level.Middle, 50, 50, 0, 5);
            DrawnLevel.AssertColor(level.At(0.68, 0.5), 5, 95, 0, 5);
        }

        [Test]
        public void ACornersAlphaGoesOverThatOfThePicture()
        {
            level.Paint("half", 200, 200, 200, 128);
            var skin = new Skin(new[] { new Pass("half", Blend.Adds) }, false);
            level.AddThing(new MadeUpModel().Add(skin, alphas: new[] { 1f, 0f, 0f, 1f }), PLACE);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.4, 0.5), 75, 75, 75, 5);
            DrawnLevel.AssertColor(level.At(0.6, 0.5), 25, 25, 25, 5);
        }

        [Test]
        public void SomebodyWhoStandsKeepsTheirLight()
        {
            float bright = 0.5f;
            level.Map.LightOn = place => new Vector3(bright);
            Entity thing = Show(new Pass("grey"));
            bright = 1f;
            level.Level.Ticks = 5;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 50, 50, 50, about: "standing");
            thing.PutAt(PLACE + new Vector3(0, 0.5f, 0), Vector3.Zero);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 100, 100, about: "moved");
        }

        [Test]
        public void AnotherLightingIsSeenAtOnce()
        {
            Entity thing = Show(new Pass("grey"));
            thing.Look.Lighting = new Lighting(Lighting.BY_COLOR, new Vector3(1, 0.5f, 0), null);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 50, 0);
        }

        [Test]
        public void SomebodyWhoTurnsIsLitAnew()
        {
            level.Map.LightOn = place => Vector3.Zero;
            Entity thing = level.AddThing(MadeUpModel.With(new Pass("grey", sides: Sides.Both)), PLACE);
            thing.Look.Lighting = new Lighting(
                Lighting.BY_MAP, Vector3.Zero, new Lamp(Vector3.One, new Vector3(-1, 0, 0)));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 100, 100, 100);
            thing.PutAt(PLACE, new Vector3(0, 60, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 50, 50, 50);
            thing.PutAt(PLACE, new Vector3(0, 180, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        // ---- What is missing, and the fog

        [Test]
        public void APictureThatIsNotThereIsShownInSquares()
        {
            Show(new Pass("not there"));
            DrawnLevel.AssertColor(level.At(0.32, 0.32), 255, 0, 255);
            DrawnLevel.AssertColor(level.At(0.68, 0.32), 0, 0, 0);
            Assert.That(level.Count(color => color.r > 10 && color.r < 245), Is.Zero, "They are not blended.");
        }

        [TestCase(Blend.Covers, 1)]
        [TestCase(Blend.Adds, 1)]
        [TestCase(Blend.Mixes, 0.5)]
        public void EveryPassHasTheFog(Blend blend, double alpha)
        {
            level.Paint("misty", 100, 100, 100, (byte)(alpha * 255));
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            Show(new Pass("misty", blend));
            double kept = Math.Exp(-0.01 * PLACE.X);
            DrawnLevel.AssertColor(
                level.Middle, alpha * kept * 100, alpha * kept * 100, alpha * (kept * 100 + (1 - kept) * 255));
        }

        // Adds a thing with a skin of these passes and draws the level.
        private Entity Show(params Pass[] passes)
        {
            Entity thing = level.AddThing(new MadeUpModel().Add(new Skin(passes, false)), PLACE);
            level.Draw();
            return thing;
        }
    }
}

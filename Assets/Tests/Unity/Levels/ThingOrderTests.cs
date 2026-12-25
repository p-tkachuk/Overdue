using System;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>In which order things are drawn, among themselves and with the map: spec.md, 6.</summary>
    public sealed class ThingOrderTests
    {
        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("red", 200, 0, 0);
            level.Paint("green", 0, 200, 0);
            level.Paint("blue", 0, 0, 200);
            level.Paint("red glass", 200, 0, 0, 128);
            level.Paint("green glass", 0, 200, 0, 128);
            level.Paint("blue glass", 0, 0, 200, 128);
        }

        [TearDown]
        public void End() => level.Dispose();

        // ---- What is solid

        [Test]
        public void TheNearerOfTwoIsSeen()
        {
            level.AddThing(MadeUpModel.Showing("red"), At(50));
            level.AddThing(MadeUpModel.Showing("green"), At(60));
            level.AddThing(MadeUpModel.Showing("blue"), At(55));
            AssertMiddle(200, 0, 0);
        }

        [TestCase("red", "green", 0, 200)]
        [TestCase("green", "red", 200, 0)]
        public void AtTheSameDepthTheHigherNumberIsSeen(string first, string second, int red, int green)
        {
            level.AddThing(MadeUpModel.Showing(first), At(50));
            level.AddThing(MadeUpModel.Showing(second), At(50));
            AssertMiddle(red, green, 0);
        }

        [Test]
        public void AHigherNumberIsSeenAlsoWhenTheOtherHasMoreToDraw()
        {
            Pass Of(string picture) => new Pass(picture);
            level.AddThing(new MadeUpModel()
                .Add(new Skin(new[] { Of("red"), Of("red"), Of("red") }, false))
                .Add(new Skin(new[] { Of("red"), Of("red") }, false)), At(50));
            level.AddThing(MadeUpModel.Showing("green"), At(50));
            AssertMiddle(0, 200, 0);
        }

        // One that is seen through but writes depth hides what comes after it, and not what was there before.
        [TestCase(true, 0)]
        [TestCase(false, 100)]
        public void OneThingIsFinishedBeforeTheNext(bool isGlassFirst, int green)
        {
            var solidGlass = new MadeUpModel().Add(new Skin(
                new[] { new Pass("red glass", Blend.Mixes, writesDepth: true) }, false));
            if (isGlassFirst)
            {
                level.AddThing(solidGlass, At(50));
            }

            level.AddThing(MadeUpModel.Showing("green"), At(60));
            if (!isGlassFirst)
            {
                level.AddThing(solidGlass, At(50));
            }

            AssertMiddle(100, green, 0);
        }

        [Test]
        public void OneSurfaceComesAfterTheOther()
        {
            level.AddThing(new MadeUpModel()
                .Add(new Skin(new[] { new Pass("red") }, false))
                .Add(new Skin(new[] { new Pass("green"), new Pass("blue", Blend.Adds) }, false)), At(50));
            AssertMiddle(0, 200, 200);
        }

        [Test]
        public void SolidThingsComeAfterTheWallsAndBeforeTheGlass()
        {
            level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(100));
            level.Map.Add(DrawnLevel.Look("blue glass", Cover.SeeThrough), DrawnLevel.Wall(40));
            level.AddThing(MadeUpModel.With(new Pass("red glass", Blend.Mixes)), At(50));
            AssertMiddle(50, 50, 100);
        }

        // ---- What is sorted

        [Test]
        public void WhatIsSortedComesAfterAllThatIsSolid()
        {
            level.AddThing(Glass("red glass"), At(50));
            level.AddThing(MadeUpModel.Showing("green"), At(60));
            AssertMiddle(100, 100, 0);
        }

        [Test]
        public void OneThingCanHaveBothKinds()
        {
            // The glass of the first is before the second, and what is solid of it is behind.
            level.AddThing(new MadeUpModel()
                .Add(Sorted("red glass"), ahead: -20)
                .Add(new Skin(new[] { new Pass("green") }, false), ahead: 20), At(50));
            level.AddThing(MadeUpModel.Showing("blue"), At(50));
            AssertMiddle(100, 0, 100);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheFarthestComesFirst(bool isNearerFirst)
        {
            level.AddThing(Glass(isNearerFirst ? "green glass" : "red glass"), At(isNearerFirst ? 50 : 60));
            level.AddThing(Glass(isNearerFirst ? "red glass" : "green glass"), At(isNearerFirst ? 60 : 50));
            AssertMiddle(50, 100, 0);
        }

        [Test]
        public void AThingIsAsFarAsItsPlaceAndNotAsItsMiddle()
        {
            // The red one stands farther off and reaches nearer.
            level.AddThing(new MadeUpModel().Add(Sorted("red glass"), ahead: -40), At(80));
            level.AddThing(Glass("green glass"), At(60));
            AssertMiddle(50, 100, 0);
        }

        [Test]
        public void ItsOffsetCountsForHowFarItIs()
        {
            Entity thing = level.AddThing(Glass("red glass"), At(40));
            thing.Look.Offset = At(40);
            level.AddThing(Glass("green glass"), At(60));
            AssertMiddle(50, 100, 0);
        }

        [Test]
        public void AsItMovesItIsSortedAnew()
        {
            Entity red = level.AddThing(new MadeUpModel().Add(Sorted("red glass")), At(80));
            level.AddThing(Glass("green glass"), At(60));
            AssertMiddle(50, 100, 0);
            level.Level.Ticks = 1;
            red.MoveTo(At(30), Vector3.Zero);
            level.Draw(0.1f);
            DrawnLevel.AssertColor(level.Middle, 50, 100, 0, about: "at 75");
            level.Draw(0.9f);
            DrawnLevel.AssertColor(level.Middle, 100, 50, 0, about: "at 35");
        }

        [Test]
        public void ItIsSortedWithTheGlassOfTheMap()
        {
            level.Map.Add(DrawnLevel.Look("blue glass", Cover.SeeThrough), DrawnLevel.Wall(50));
            level.AddThing(Glass("red glass"), At(60));
            level.AddThing(Glass("green glass"), At(40));
            AssertMiddle(25, 100, 50);
        }

        [Test]
        public void ItIsSortedWithTheSmokeOfOthers()
        {
            using var smoke = new OthersPane(50, new Color(0, 0, 200 / 255f, 0.5f));
            level.AddThing(Glass("red glass"), At(60));
            level.AddThing(Glass("green glass"), At(40));
            AssertMiddle(25, 100, 50);
        }

        [Test]
        public void NothingComesBetweenThePassesOfASortedSkin()
        {
            // Glass of the map writes depth, so a pass that came after it would not be seen.
            level.Map.Add(DrawnLevel.Look("blue glass", Cover.SeeThrough), DrawnLevel.Wall(40));
            level.AddThing(new MadeUpModel().Add(new Skin(new[]
            {
                new Pass("green", Blend.Mixes, writesDepth: false), new Pass("red", Blend.Adds, writesDepth: false),
            }, true)), At(60));
            AssertMiddle(100, 100, 100);
        }

        [Test]
        public void PassesOfASortedSkinComeInTheirOrder()
        {
            level.AddThing(new MadeUpModel().Add(new Skin(new[]
            {
                new Pass("red", Blend.Adds, writesDepth: false),
                new Pass("green glass", Blend.Mixes, writesDepth: false),
                new Pass("blue", Blend.Adds, writesDepth: false),
                new Pass("red glass", Blend.Mixes, writesDepth: false),
            }, true)), At(60));

            // (((200, 0, 0) mixed with green) and blue) mixed with red.
            AssertMiddle(150, 50, 100);
        }

        [Test]
        public void SurfacesOfASortedThingComeInTheirOrder()
        {
            level.AddThing(new MadeUpModel()
                .Add(Sorted("red glass"), ahead: -5).Add(Sorted("green glass")).Add(Sorted("blue glass"), ahead: 5),
                At(60));
            AssertMiddle(25, 50, 100);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OfTwoEquallyFarTheHigherNumberComesLast(bool isRedFirst)
        {
            level.AddThing(Glass(isRedFirst ? "red glass" : "green glass"), At(60));
            level.AddThing(Glass(isRedFirst ? "green glass" : "red glass"), At(60));
            for (int frame = 0; frame < 3; frame++)
            {
                level.Shown.Eye = new Eye(new Vector3(frame, 0, 0), Vector3.Zero, 90);
                AssertMiddle(isRedFirst ? 50 : 100, isRedFirst ? 100 : 50, 0);
            }
        }

        // Two panes that cross in the middle of the picture, both in one surface: the second one is the nearer on one side
        // and the farther on the other, and comes last on both.
        [TestCase(true)]
        [TestCase(false)]
        public void TrianglesOfAPassComeInTheirOrder(bool isSorted)
        {
            level.Paint("glass", 200, 200, 200, 128);
            var skin = new Skin(
                new[] { new Pass("glass", Blend.Mixes, writesDepth: false, sides: Sides.Both) }, isSorted);
            level.AddThing(MadeUpModel.Crossing(skin, new Vector3(1, 0, 0), new Vector3(0, 1, 0)), At(60));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.45, 0.5), 50, 100, 0, about: "on the left");
            DrawnLevel.AssertColor(level.At(0.55, 0.5), 50, 100, 0, about: "on the right");
        }

        [Test]
        public void ASortedSkinCanBeSolidWhereItHasPixels()
        {
            level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(100));
            level.AddThing(new MadeUpModel().Add(new Skin(new[]
            {
                new Pass("red", alphaTest: AlphaTest.HalfOrMore),
                new Pass("blue", Blend.Adds, AlphaTest.AboveZero, DepthTest.InFront, false),
            }, true)), At(60));
            AssertMiddle(200, 0, 0);
        }

        private static Vector3 At(float ahead) => new Vector3(ahead, 0, 0);

        private static Skin Sorted(string picture) =>
            new Skin(new[] { new Pass(picture, Blend.Mixes, AlphaTest.AboveZero, writesDepth: false) }, true);

        private static MadeUpModel Glass(string picture) => new MadeUpModel().Add(Sorted(picture));

        private void AssertMiddle(int red, int green, int blue)
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }
    }
}

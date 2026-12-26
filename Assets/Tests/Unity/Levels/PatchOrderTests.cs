using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>
    /// In which order patches are drawn, among themselves, with the map and with things: spec.md, 4. What is half seen
    /// through leaves half of what is there, so the last one can be told by its colour.
    /// </summary>
    public sealed class PatchOrderTests
    {
        private static readonly PatchPaint RED = MadeUpPatches.Glass(200, 0, 0);
        private static readonly PatchPaint GREEN = MadeUpPatches.Glass(0, 200, 0);
        private static readonly PatchPaint BLUE = MadeUpPatches.Glass(0, 0, 200);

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
        }

        [TearDown]
        public void End() => level.Dispose();

        // ---- Among themselves

        [TestCase(true)]
        [TestCase(false)]
        public void TheFarthestComesFirst(bool isFarFirst)
        {
            // Both are at the same distance, and count as being elsewhere.
            Patch far = At(RED, new Vector3(90, 0, 0));
            Patch near = At(GREEN, new Vector3(0, 80, 0));
            level.Shown.Patches.AddRange(isFarFirst ? new[] { far, near } : new[] { near, far });
            AssertMiddle(50, 100, 0);
        }

        [Test]
        public void ThoseAtOnePlaceComeAsTheListHasThem()
        {
            // The same paint comes twice, with another in between.
            foreach (PatchPaint paint in new[] { RED, GREEN, RED, BLUE })
            {
                level.Shown.Patches.Add(At(paint, new Vector3(60, 0, 0)));
            }

            AssertMiddle(200 / 4 + 200 / 16, 200 / 8, 100);
        }

        [Test]
        public void ThoseThatFollowEachOtherWithOnePaintAreSortedTooWhenTheirPlacesDiffer()
        {
            level.Shown.Patches.Add(At(BLUE, new Vector3(300, 0, 0)));
            level.Shown.Patches.Add(At(BLUE, new Vector3(40, 0, 0)));
            level.Shown.Patches.Add(At(GREEN, new Vector3(100, 0, 0)));
            AssertMiddle(0, 50, 125);
        }

        [Test]
        public void ThoseOfOneDistanceComeAsTheListHasThem()
        {
            Vector3[] places =
            {
                new Vector3(60, 0, 0), new Vector3(0, 60, 0), new Vector3(0, 0, -60), new Vector3(-60, 0, 0),
            };
            PatchPaint[] paints = { RED, GREEN, BLUE, RED };
            for (int first = 0; first < places.Length; first++)
            {
                level.Shown.Patches.Clear();
                for (int index = 0; index < places.Length; index++)
                {
                    level.Shown.Patches.Add(At(paints[index], places[(first + index) % places.Length]));
                }

                AssertMiddle(100 + 12, 25, 50);
            }
        }

        [Test]
        public void ThoseOfOneDistanceKeepTheirOrderAlsoWhenThereAreMany()
        {
            // Each covers those before it, but for a strip on the left, which is brighter from one to the next.
            const int LAYERS = 40;
            const float STRIP = 100f / LAYERS;
            PatchPaint[] bare =
            {
                MadeUpPatches.Bare(PatchBlend.Mixes), MadeUpPatches.Bare(PatchBlend.Mixes, PatchDepth.Always),
            };
            for (int layer = 0; layer < LAYERS; layer++)
            {
                var at = new Vector3(0, 0, layer % 2 == 0 ? 60 : -60);
                var grey = new Vector4(new Vector3((layer + 1f) / LAYERS), 1f);
                level.Shown.Patches.Add(MadeUpPatches.Of(
                    bare[layer % 3 / 2], DrawnLevel.Wall(50, 50 - layer * STRIP, -50), at, grey));
            }

            level.Draw();
            for (int layer = 0; layer < LAYERS; layer++)
            {
                double grey = 255.0 * (layer + 1) / LAYERS;
                DrawnLevel.AssertColor(level.At((layer + 0.5) / LAYERS, 0.5), grey, grey, grey, about: $"{layer}");
            }
        }

        // ---- With people and things

        [TestCase(true)]
        [TestCase(false)]
        public void OneComesAfterAThingThatIsAsFar(bool isInFront)
        {
            Glass(80);
            level.Shown.Patches.Add(MadeUpPatches.Of(
                GREEN, DrawnLevel.Wall(isInFront ? 50 : 90), new Vector3(80, 0, 0)));
            AssertMiddle(50, 100, 0);
        }

        // The two things and the patch are at one place, and the eye goes about. Next to it the eye has none of its
        // numbers round, so that the least error in how far they are would show.
        [Test]
        public void OneComesAfterTwoThingsThatAreAsFarFromEverywhere()
        {
            var place = new Vector3(61.37f, 3.21f, -1.73f);
            Glass(place);
            Glass(place, "green glass");
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, DrawnLevel.Wall(50), place));
            for (int step = 0; step < 24; step++)
            {
                var eye = new Vector3(-0.77f * step, 1.13f + 0.37f * (step % 7), -2.9f + 0.41f * (step % 5));
                level.Shown.Eye = new Eye(eye, Vector3.Zero, 90f);
                level.Draw();
                DrawnLevel.AssertColor(level.Middle, 25, 50, 100, about: $"from {eye}");
            }
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        [TestCase(0.5f)]
        public void NothingComesBetweenThePassesOfAThing(float farther)
        {
            var skin = new Skin(
                new[] { "red glass", "green glass" }.Select(
                    picture => new Pass(picture, Blend.Mixes, writesDepth: false)).ToArray(), true);
            level.AddThing(new MadeUpModel().Add(skin), new Vector3(80, 0, 0));
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, DrawnLevel.Wall(50), new Vector3(80 + farther, 0, 0)));
            if (farther > 0)
            {
                AssertMiddle(50, 100, 25);
            }
            else
            {
                AssertMiddle(25, 50, 100);
            }
        }

        [Test]
        public void TheyComeBetweenTheThings()
        {
            Glass(80);
            Glass(40, "green glass");
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, DrawnLevel.Wall(100), new Vector3(60, 0, 0)));
            AssertMiddle(25, 100, 50);
        }

        [Test]
        public void ASolidThingIsThereBeforeThem()
        {
            level.AddThing(MadeUpModel.Showing("red"), new Vector3(80, 0, 0));
            level.Shown.Patches.Add(At(GREEN, new Vector3(300, 0, 0)));
            AssertMiddle(100, 100, 0);
            level.Shown.Patches.Clear();
            level.Shown.Patches.Add(MadeUpPatches.Across(GREEN, 100));
            AssertMiddle(200, 0, 0);
        }

        [Test]
        public void TheyLeaveTheThingsInTheirOrder()
        {
            // Two things at one place, and a patch that counts as there too, and one each before and behind.
            Glass(80);
            Glass(80, "green glass");
            AssertMiddle(50, 100, 0);
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, Aside(), new Vector3(80, 0, 0)));
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, Aside(), new Vector3(70, 0, 0)));
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, Aside(), new Vector3(90, 0, 0)));
            AssertMiddle(50, 100, 0);
        }

        // ---- With the map

        [Test]
        public void TheyComeBetweenTheGlassOfTheMap()
        {
            level.Map.Add(DrawnLevel.Look("red glass", Cover.SeeThrough), DrawnLevel.Wall(80));
            level.Map.Add(DrawnLevel.Look("green glass", Cover.SeeThrough), DrawnLevel.Wall(40));
            level.Shown.Patches.Add(At(BLUE, new Vector3(60, 0, 0)));
            AssertMiddle(25, 100, 50);
        }

        [Test]
        public void TheyComeBeforeTheTrailOfThePointer()
        {
            level.Shown.Pointer = new FloatingPointer { IsShown = true, Place = new Vector3(20, 0, 0) };
            level.Shown.Pointer.Trail.AddRange(new[] { new Vector3(50, 25, 0), new Vector3(50, -25, 0) });
            level.Shown.Patches.Add(MadeUpPatches.Of(RED, DrawnLevel.Wall(30), new Vector3(30, 0, 0)));

            // The trail has an alpha of 0.195 in its middle.
            AssertMiddle(100 * 0.805 + 50, 50, 50);
        }

        // The fog adds its colour to what is there, so that it would be covered in part by one that came after it.
        [Test]
        public void TheyComeBeforeTheBodiesThatAreFog()
        {
            level.Map.Fogs = new[]
            {
                new FogBody(1, Vector3.One, DrawnLevel.Wall(80).Select(place => new FogCorner(place, 0.4f)).ToArray(),
                    new[] { 0, 1, 2, 0, 2, 3 }, 0f, new float[0]),
            };
            level.Shown.Patches.Add(At(RED, new Vector3(50, 0, 0)));
            AssertMiddle(202, 102, 102);
        }

        // ---- Those that count as nowhere

        [Test]
        public void WithoutAPlaceTheyComeAfterTheWallsAndTheSky()
        {
            level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(100, 100, 0));
            level.SetSky(0f, Vector3.Zero, "green", "green", "green", "green", "green", "green");
            level.Map.SkyPieces.Add(new SkyPiece(1, Sky(1, 1), Sky(-1, 1), Sky(-1, -1), Sky(1, -1)));
            level.Shown.Patches.Add(MadeUpPatches.Of(RED, DrawnLevel.Wall(90), null));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 100, 100, 0, about: "before the wall");
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 100, 100, 0, about: "before the sky");
            level.Shown.Patches[0] = MadeUpPatches.Of(RED, DrawnLevel.Wall(110), null);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 200, 0, about: "behind the wall");
        }

        [Test]
        public void ADoorBehindOneWithoutAPlaceCoversIt()
        {
            int door = level.Map.AddBody(new Vector3(100, -100, -75), new Vector3(100, 100, 75));
            level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(100, 100, 0), body: door);
            level.AddThing(door);
            level.Shown.Patches.Add(MadeUpPatches.Of(RED, DrawnLevel.Wall(50), null));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.25, 0.5), 0, 200, 0);
            DrawnLevel.AssertColor(level.At(0.75, 0.5), 100, 0, 0);
        }

        [Test]
        public void AThingBehindOneWithoutAPlaceCoversIt()
        {
            level.AddThing(MadeUpModel.Showing("green"), new Vector3(80, 0, 0));
            level.Shown.Patches.Add(MadeUpPatches.Of(RED, DrawnLevel.Wall(50), null));
            AssertMiddle(0, 200, 0);
            DrawnLevel.AssertColor(level.At(0.1, 0.1), 100, 0, 0);
        }

        [Test]
        public void WithoutAPlaceTheyComeBeforeAllOthersAndAsTheListHasThem()
        {
            level.Shown.Patches.Add(At(GREEN, new Vector3(4000, 0, 0)));
            level.Shown.Patches.Add(MadeUpPatches.Of(RED, DrawnLevel.Wall(50), null));
            level.Shown.Patches.Add(MadeUpPatches.Of(BLUE, DrawnLevel.Wall(60), null));
            AssertMiddle(25, 100, 50);
        }

        // A corner of the whole side of the sky that lies ahead.
        private static SkyCorner Sky(float y, float z) => new SkyCorner(
            new Vector3(1000, y * 1000, z * 1000), new System.Numerics.Vector2((1 - y) / 2, (1 - z) / 2));

        private static Vector3[] Aside() => DrawnLevel.Wall(50, 50, 40);

        private static Patch At(PatchPaint paint, Vector3 at) => MadeUpPatches.Of(paint, DrawnLevel.Wall(50), at);

        // A pane that is half seen through and hides nothing.
        private void Glass(float distance, string picture = "red glass") =>
            Glass(new Vector3(distance, 0, 0), picture);

        private void Glass(Vector3 place, string picture = "red glass") => level.AddThing(
            MadeUpModel.With(new Pass(picture, Blend.Mixes, writesDepth: false), isSorted: true), place);

        private void AssertMiddle(double red, double green, double blue)
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }
    }
}

using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Fog, and bodies that are fog: spec.md, 10.</summary>
    public sealed class FogDrawingTests
    {
        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("grey", 100, 100, 100);
        }

        [TearDown]
        public void End() => level.Dispose();

        [TestCase(0.001f, 100f)]
        [TestCase(0.01f, 100f)]
        [TestCase(0.01f, 40f)]
        public void WhatIsFartherAwayHasMoreOfTheFogsColour(float density, float distance)
        {
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(distance, distance, -distance, distance, -distance));
            level.Level.Weather.Fog = new Fog(density, new Vector3(0, 0.5f, 2f));
            level.Draw();
            double kept = Math.Exp(-density * distance);

            // Everywhere the same, as it goes by the distance ahead of the eye's plane. The colour is limited to 1.
            foreach ((double across, double down) in new[] { (0.5, 0.5), (0.01, 0.01), (0.99, 0.5) })
            {
                DrawnLevel.AssertColor(level.At(across, down),
                    kept * 100, kept * 100 + (1 - kept) * 127.5, kept * 100 + (1 - kept) * 255);
            }
        }

        [Test]
        public void ItIsWorkedOutForEachPixel()
        {
            // A wall that goes away from the eye on its left, from 50 to 1000 units.
            level.Map.Add(DrawnLevel.Look("grey"), new[]
            {
                new Vector3(50, 40, 900), new Vector3(1000, 40, 900),
                new Vector3(1000, 40, -900), new Vector3(50, 40, -900),
            });
            level.Level.Weather.Fog = new Fog(0.005f, Vector3.One);
            level.Draw();
            foreach (int column in new[] { 20, 50, 65, 72 })
            {
                double left = 1 - (column + 0.5) / DrawnLevel.WIDTH * 2;
                double kept = Math.Exp(-0.005 * 40 / left);
                double expected = kept * 100 + (1 - kept) * 255;
                DrawnLevel.AssertColor(level.At(column, 60), expected, expected, expected);
            }
        }

        [Test]
        public void FogDoesNotChangeHowMuchOneSeesThroughAGlass()
        {
            level.Paint("glass", 200, 0, 0, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(100));
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitY);
            level.Draw();
            double kept = Math.Exp(-1);
            DrawnLevel.AssertColor(level.Middle, kept * 100, (1 - kept) * 128, 0);
        }

        [TestCase(OthersPane.SOLID, 1f)]
        [TestCase(OthersPane.SEEN_THROUGH, 0.5f)]
        public void ThingsOfOthersHaveTheSameFog(int queue, float alpha)
        {
            level.Prepare();
            using var thing = new OthersPane(80, new Color(0.8f, 0.4f, 0, alpha), queue);
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            level.Draw();
            double kept = Math.Exp(-0.8);
            foreach ((double across, double down) in new[] { (0.5, 0.5), (0.01, 0.01) })
            {
                DrawnLevel.AssertColor(level.At(across, down),
                    kept * 204 * alpha, kept * 102 * alpha, (1 - kept) * 255 * alpha);
            }
        }

        [Test]
        public void ABodyOfFogAddsItsColour()
        {
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(100));
            level.Map.Fogs = new[] { Body(50, new Vector3(1f, 0.5f, 0.2f), 0.4f, 0.4f) };
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 202, 151, 120);
        }

        [Test]
        public void ItsStrengthGoesEvenlyFromCornerToCorner()
        {
            level.Map.Fogs = new[] { Body(50, Vector3.One, 0.8f, 0f) };
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.5, 0.25), 153, 153, 153, 4);
            DrawnLevel.AssertColor(level.At(0.1, 0.75), 51, 51, 51, 4);
        }

        [Test]
        public void ItIsSeenFromBothSidesAndHidesNothing()
        {
            // Two bodies, one behind the other in either order, and the back of a third one.
            FogBody turned = Body(70, Vector3.UnitZ, 0.3f, 0.3f, triangles: new[] { 0, 2, 1, 0, 3, 2 });
            level.Map.Fogs = new[] { Body(50, Vector3.UnitX, 0.4f, 0.4f), Body(60, Vector3.UnitY, 0.2f, 0.2f), turned };
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 102, 51, 76);
        }

        [Test]
        public void WhatIsNearerHidesIt()
        {
            level.Paint("red glass", 100, 0, 0, 128);
            level.Pictures.Add("grate", MadeUpPictures.Stripes(
                50, new Color32(0, 90, 0, 255), new Color32(0, 90, 0, 0)));
            level.Map.Add(DrawnLevel.Look("grey"), DrawnLevel.Wall(30, 30, 15));
            level.Map.Add(DrawnLevel.Look("red glass", Cover.SeeThrough), DrawnLevel.Wall(30, 15, 0));
            level.Map.Add(DrawnLevel.Look("grate", Cover.CutOut), DrawnLevel.Wall(50, 0, -50));
            level.Map.Fogs = new[] { Body(60, Vector3.UnitZ, 1f, 1f) };
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.125, 0.5), 100, 100, 100);
            DrawnLevel.AssertColor(level.At(0.375, 0.5), 50, 0, 0);
            DrawnLevel.AssertColor(level.At(0.6, 0.5), 0, 90, 0);
            DrawnLevel.AssertColor(level.At(0.9, 0.5), 0, 0, 255);
        }

        [Test]
        public void ItComesAfterTheGlassesWhereverItIs()
        {
            level.Paint("glass", 0, 0, 0, 128);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(90));
            level.Map.Fogs = new[] { Body(50, Vector3.UnitX, 0.4f, 0.4f) };
            level.Prepare();
            using var smoke = new OthersPane(20, new Color(0, 0, 0, 0.5f));

            // The smoke stands before it and is seen through, but was drawn before it and hides it.
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
            level.Map.Fogs = new FogBody[0];
        }

        [Test]
        public void ItPulses()
        {
            FogBody body = Body(50, Vector3.One, 0.8f, 0.8f, 0.1f, new[] { 0f, 0.2f, 0.9f });
            level.Map.Fogs = new[] { body };
            foreach ((int ticks, double strength) in new[] { (0, 0.7), (1, 0.5), (2, 0.0), (3, 0.7), (3001, 0.5) })
            {
                level.Level.Ticks = ticks;
                level.Draw(0.6f);
                DrawnLevel.AssertColor(level.Middle, strength * 255, strength * 255, strength * 255);
            }
        }

        [Test]
        public void TheFogThatIsEverywhereChangesItToo()
        {
            level.Map.Fogs = new[] { Body(100, Vector3.UnitX, 0.5f, 0.5f) };
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            level.Draw();
            double kept = Math.Exp(-1);
            DrawnLevel.AssertColor(level.Middle, kept * 127.5, 0, (1 - kept) * 127.5);
        }

        [Test]
        public void ItIsDrawnWhatEverCanBeSeen()
        {
            level.Map.SeesBox = (lowest, highest) => false;
            level.Map.Fogs = new[] { Body(50, Vector3.One, 1f, 1f) };
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 255, 255, 255);
        }

        // A wall of fog across the whole view.
        private static FogBody Body(
            float distance, Vector3 color, float topStrength, float bottomStrength, float fade = 0f,
            float[] pulse = null, int[] triangles = null)
        {
            Vector3[] wall = DrawnLevel.Wall(distance, distance, -distance, distance * 0.75f, -distance * 0.75f);
            return new FogBody(1, color,
                wall.Select((place, at) => new FogCorner(place, at < 2 ? topStrength : bottomStrength)).ToArray(),
                triangles ?? new[] { 0, 1, 2, 0, 2, 3 }, fade, pulse ?? new float[0]);
        }
    }
}

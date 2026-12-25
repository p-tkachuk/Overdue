using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Profiling;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// The pointer that floats in the level, and its trail: spec.md, 10. A hundred units ahead of the eye the picture is
    /// 200 units wide and 150 high.
    /// </summary>
    public sealed class ThingPointerTests
    {
        private const string NAME = "pointer";
        private const float AHEAD = 100;
        private const int FRAMES = 40;

        // How bright a white band with the alpha 0.2 is on black.
        private const int FIRST = 51;

        private DrawnLevel level;
        private FloatingPointer pointer;

        // What a test makes only so that something is counted.
        private object kept;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel(pointer: NAME);
            pointer = new FloatingPointer { IsShown = true, Place = new Vector3(AHEAD, 0, 0) };
            level.Shown.Pointer = pointer;
        }

        [TearDown]
        public void End() => level.Dispose();

        // ---- The model

        [Test]
        public void ItIsWhereItIsSaidToBeInThisFrame()
        {
            AddRed();
            AssertRed(0, 0, true);
            level.Level.Ticks++;
            pointer.Place = new Vector3(AHEAD, 60, 30);
            AssertRed(0, 0, false);
            AssertRed(60, 30, true);
        }

        [Test]
        public void ItIsTurnedAndScaled()
        {
            // The pane is 40 by 30, and stands 30 units aside of the place it turns about.
            level.Models.Add(NAME, new MadeUpModel().Add(Red(), aside: 30));
            pointer.Angles = new Vector3(0, 0, -90);
            AssertRed(0, 30, true);
            AssertRed(30, 0, false);
            pointer.Angles = Vector3.Zero;
            pointer.Scale = 2;
            AssertRed(60, 0, true);
            AssertRed(30, 25, true);
            pointer.Scale = 1;
            AssertRed(60, 0, false);
            AssertRed(30, 25, false);
        }

        [Test]
        public void ItShowsItsFirstFrame()
        {
            level.Models.Add(NAME, new MadeUpModel(new Vector3(0, -40, 0), new Vector3(0, 40, 0)).Add(Red()));
            AssertRed(-40, 0, true);
            AssertRed(40, 0, false);
        }

        [TestCase(PassLight.Whole)]
        [TestCase(PassLight.WithoutLamp)]
        [TestCase(PassLight.LampAlone)]
        public void TheDarkDoesNotTouchIt(PassLight light)
        {
            level.Map.LightOn = place => new Vector3(0.2f);
            level.Models.Add(NAME, MadeUpModel.With(new Pass(level.Paint("red", 255, 0, 0), light: light)));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 255, 0, 0);
        }

        [Test]
        public void NothingIsAskedAboutWhetherItCanBeSeen()
        {
            AddRed();
            level.Map.SeesBox = (lowest, highest) => false;
            AssertRed(0, 0, true);
            Assert.That(level.Map.AskedBoxes, Is.Empty);
        }

        [Test]
        public void WhatIsNearerHidesIt()
        {
            AddRed();
            Entity thing = level.AddThing(
                MadeUpModel.Showing(level.Paint("green", 0, 255, 0)), new Vector3(AHEAD - 10, 0, 0));
            AssertRed(0, 0, false);
            thing.Look.IsHidden = true;
            AssertRed(0, 0, true);
        }

        [Test]
        public void ItComesAfterTheSolidThings()
        {
            AddRed();
            level.AddThing(MadeUpModel.Showing(level.Paint("green", 0, 255, 0)), pointer.Place);
            AssertRed(0, 0, true);
        }

        [Test]
        public void WhatOfItIsSortedIsSortedByItsPlace()
        {
            level.Models.Add(NAME, MadeUpModel.With(
                new Pass(level.Paint("red", 255, 0, 0, 128), Blend.Mixes, writesDepth: false), isSorted: true));
            level.AddThing(
                MadeUpModel.With(
                    new Pass(level.Paint("green", 0, 255, 0, 128), Blend.Mixes, writesDepth: false), isSorted: true),
                new Vector3(AHEAD, 0, 0));
            pointer.Place = new Vector3(AHEAD - 20, 0, 0);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 128, 64, 0);
            pointer.Place = new Vector3(AHEAD + 20, 0, 0);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 64, 128, 0);
        }

        [Test]
        public void ItComesAndGoes()
        {
            AddRed();
            AssertRed(0, 0, true);
            pointer.IsShown = false;
            AssertRed(0, 0, false);
            pointer.IsShown = true;
            AssertRed(0, 0, true);
            level.Shown.Pointer = null;
            AssertRed(0, 0, false);
        }

        [Test]
        public void ItIsMadeBeforeItIsSeen()
        {
            AddRed();
            pointer.IsShown = false;
            level.Draw();
            Assert.That(level.Models.AskedAhead, Does.Contain(NAME));
            Assert.That(level.Pictures.AskedAhead, Does.Contain("red"));
            AssertRed(0, 0, false);
            level.Models.Asked.Clear();
            pointer.IsShown = true;
            AssertRed(0, 0, true);
            Assert.That(level.Models.Asked, Is.Empty);
        }

        [Test]
        public void WithoutItsModelTheLevelIsDrawnAllTheSame()
        {
            level.Map.Add(DrawnLevel.Look(level.Paint("blue", 0, 0, 255)), DrawnLevel.Wall(AHEAD));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 255);
        }

        // ---- The trail

        [Test]
        public void TheTrailIsABandTwoUnitsHigh()
        {
            // Ten units ahead a unit is 8 pixels high.
            AddTrail(new Vector3(10, 5, 0), new Vector3(10, -5, 0));
            level.Draw();
            Assert.That(Bright(level.At(0.5, 0.5)), Is.True);
            int rows = Enumerable.Range(0, DrawnLevel.HEIGHT).Count(row => Bright(level.At(80, row)));
            Assert.That(rows, Is.EqualTo(16).Within(1));
            Assert.That(level.FirstRow(80, Bright), Is.EqualTo(52).Within(1));
            Assert.That(Bright(level.At(0.2, 0.5)), Is.False);
            Assert.That(Bright(level.At(0.8, 0.5)), Is.False);
        }

        [Test]
        public void ItFadesFromPlaceToPlaceHoweverManyThereAre()
        {
            // The places are 16 pixels apart, the first one 16 pixels from the left.
            Vector3[] places = Enumerable.Range(0, 9).Select(place => new Vector3(10, 8 - 2 * place, 0)).ToArray();
            AddTrail(places);
            level.Draw();
            for (int place = 0; place < places.Length; place++)
            {
                int across = 16 + 16 * place;
                AssertGrey(level.At(place == 0 ? across : across - 1, 60), FIRST - 2.55 * place);
            }

            AssertGrey(level.At(24, 60), FIRST - 1.28);
        }

        [TestCase(5f, -5f)]
        [TestCase(-5f, 5f)]
        public void ItIsSeenFromBothSides(float from, float to)
        {
            AddTrail(new Vector3(10, from, 0), new Vector3(10, to, 0));
            level.Draw();
            Assert.That(Bright(level.Middle), Is.True);
        }

        [Test]
        public void ItIsHiddenByWhatIsNearerAndHidesNothing()
        {
            AddTrail(new Vector3(50, 25, 0), new Vector3(50, -25, 0));
            MadeUpModel blue = MadeUpModel.With(
                new Pass(level.Paint("blue", 0, 0, 200), Blend.Adds, writesDepth: false), isSorted: true);
            Entity glass = level.AddThing(blue, new Vector3(AHEAD, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, FIRST - 1, FIRST - 1, 200 * 0.8 + FIRST);
            glass.PutAt(new Vector3(30, 0, 0), Vector3.Zero);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, FIRST - 1, FIRST - 1, 200 * 0.8 + FIRST);
            glass.Look.IsHidden = true;
            level.AddThing(MadeUpModel.Showing(level.Paint("dark", 0, 20, 0)), new Vector3(30, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 20, 0);
        }

        [Test]
        public void ItIsSeenThroughItself()
        {
            // It goes to the right and comes back behind that.
            AddTrail(
                new Vector3(10, 5, 0), new Vector3(10, -5, 0), new Vector3(12, -5, 0), new Vector3(12, 5, 0));
            level.Draw();
            AssertGrey(level.Middle, (1 - (1 - 0.195) * (1 - 0.175)) * 255);
        }

        [Test]
        public void TheFogLiesOverIt()
        {
            AddTrail(new Vector3(50, 25, 0), new Vector3(50, -25, 0));
            level.Level.Weather.Fog = new Fog(0.02f, Vector3.UnitX);
            level.Draw();
            double white = 0.195 * Math.Exp(-0.02 * 50) * 255;
            DrawnLevel.AssertColor(level.Middle, 0.195 * 255, white, white, tolerance: 2);
        }

        [Test]
        public void ItTakesTwoPlacesAndThePointer()
        {
            AddTrail(new Vector3(10, 0, 0));
            level.Draw();
            AssertGrey(level.Middle, 0);
            AddTrail(new Vector3(10, 5, 0), new Vector3(10, -5, 0));
            level.Draw();
            Assert.That(Bright(level.Middle), Is.True);
            pointer.IsShown = false;
            level.Draw();
            AssertGrey(level.Middle, 0);
            pointer.IsShown = true;
            pointer.Trail.Clear();
            level.Draw();
            AssertGrey(level.Middle, 0);
        }

        [Test]
        public void NothingOfALongerTrailIsLeft()
        {
            AddTrail(Enumerable.Range(0, FloatingPointer.LONGEST_TRAIL)
                .Select(place => new Vector3(10, place < 2 ? 5 : -1, 0)).ToArray());
            level.Draw();
            Assert.That(Bright(level.Middle), Is.True);
            AddTrail(new Vector3(10, 5, 0), new Vector3(10, 3, 0));
            level.Draw();
            AssertGrey(level.Middle, 0);
        }

        // ---- Both

        [Test]
        public void TheyLeaveNoGarbage()
        {
            AddRed();
            AddTrail(Enumerable.Repeat(pointer.Place, FloatingPointer.LONGEST_TRAIL).ToArray());
            level.Draw();
            Move();
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            kept = new byte[1];
            Move();
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.EqualTo(1), "One is the test's own.");
        }

        private void Move()
        {
            for (int frame = 0; frame < FRAMES; frame++)
            {
                pointer.Place = new Vector3(AHEAD, frame, 0);
                pointer.Angles = new Vector3(0, 0, frame * 9);
                pointer.Scale = 1 + frame * 0.01f;
                pointer.Trail.RemoveAt(pointer.Trail.Count - 1);
                pointer.Trail.Insert(0, pointer.Place);
                level.View.Show(level.Shown, 0.5f);
            }
        }

        private void AddRed() => level.Models.Add(NAME, new MadeUpModel().Add(Red()));

        private Skin Red() => new Skin(new[] { new Pass(level.Paint("red", 255, 0, 0)) }, false);

        private void AddTrail(params Vector3[] places)
        {
            pointer.Trail.Clear();
            pointer.Trail.AddRange(places);
        }

        private void AssertRed(float y, float z, bool isSeen)
        {
            level.Draw();
            Color32 color = level.At(0.5 - y / 200, 0.5 - z / 150);
            Assert.That(color.r > 200 && color.g < 50, Is.EqualTo(isSeen), $"at {y}, {z}: {color}");
        }

        private static bool Bright(Color32 color) => color.r > 20 && color.g == color.r && color.b == color.r;

        private static void AssertGrey(Color32 color, double grey) =>
            DrawnLevel.AssertColor(color, grey, grey, grey, tolerance: 2);
    }
}

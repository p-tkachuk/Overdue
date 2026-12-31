using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// Where a thing is, what it shows of its model, and when it is not drawn: spec.md, 3 and 7. A hundred units ahead of
    /// the eye the picture is 200 units wide and 150 high.
    /// </summary>
    public sealed class ThingStandingTests
    {
        private const float AHEAD = 100;

        private DrawnLevel level;
        private Pass red;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            red = new Pass(level.Paint("red", 255, 0, 0));
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void AThingStandsWhereItsPlaceIs()
        {
            Entity thing = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            AssertPane(0, 0);
            thing.PutAt(new Vector3(AHEAD, 50, 30), Vector3.Zero);
            AssertPane(50, 30);
        }

        [Test]
        public void BetweenTwoTicksItIsOnItsWay()
        {
            Entity thing = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            level.Level.Ticks = 1;
            thing.MoveTo(new Vector3(AHEAD, 40, 0), Vector3.Zero);
            AssertPane(10, 0, 0.25f);
            AssertPane(30, 0, 0.75f);
            level.Level.Ticks = 2;
            AssertPane(40, 0, 0.25f);
        }

        [Test]
        public void BetweenTwoTicksItIsGrowing()
        {
            // The middle of the pane goes up by 30 units as it becomes twice as high.
            MadeUpModel model = MadeUpModel.With(red);
            model.StaysWhenScaled = new Vector3(0, 0, -30);
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 0, 0));
            level.Level.Ticks = 1;
            thing.ScaleTo(new Vector3(1, 1, 2));
            level.Draw(0.5f);
            AssertMiddle(0, 15);
            level.Level.Ticks = 2;
            level.Draw(0.5f);
            AssertMiddle(0, 30);
        }

        [Test]
        public void ItTurnsTheShorterWayRound()
        {
            // The pane stands 30 units aside of the place it turns about.
            MadeUpModel model = new MadeUpModel().Add(new Skin(new[] { red }, false), 10, 10, aside: 30);
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 0, 0), new Vector3(0, 0, 350));
            level.Level.Ticks = 1;
            thing.MoveTo(thing.Place, new Vector3(0, 0, 10));
            level.Draw(0.5f);
            AssertMiddle(30, 0);
        }

        // The pane stands 30 units to the left and 30 above. What comes nearer lies farther out in the picture.
        [TestCase(0, 0, 90, 30, -30)]
        [TestCase(0, 0, -30, 11, 41)]
        [TestCase(0, 20, 0, 31.5f, 33.6f)]
        [TestCase(20, 0, 0, 27.3f, 25.5f)]
        public void ItIsTurnedAsTheModelSays(float pitch, float yaw, float roll, float y, float z)
        {
            var model = new MadeUpModel(new Vector3(0, 30, 30));
            model.Add(new Skin(new[] { red }, false), 10, 10);
            level.AddThing(model, new Vector3(AHEAD, 0, 0), new Vector3(pitch, yaw, roll));
            level.Draw();
            AssertMiddle(y, z);
        }

        [Test]
        public void ItIsScaledAlongItsOwnAxes()
        {
            Entity thing = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            thing.Look.Scale = new Vector3(5, 2, 0.5f);
            level.Draw();
            AssertSize(80, 15);
            thing.PutAt(thing.Place, new Vector3(0, 0, 90));
            level.Draw();
            AssertSize(15, 80);
        }

        [Test]
        public void WhereAScaledModelStandsTheModelSays()
        {
            MadeUpModel model = MadeUpModel.With(red);
            model.StaysWhenScaled = new Vector3(0, 0, -15);
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 0, 0));
            thing.Look.Scale = new Vector3(1, 1, 3);
            level.Draw();
            AssertMiddle(0, 30);
            thing.Look.ScalesWhole = true;
            level.Draw();
            AssertMiddle(0, 0);
        }

        [Test]
        public void TwoAxesCanBeTurnedOver()
        {
            level.Pictures.Add("two", MadeUpPictures.Stripes(8, Color.red, Color.green));
            Entity thing = level.AddThing(
                MadeUpModel.With(new Pass("two", sides: Sides.Front)), new Vector3(AHEAD, 0, 0));
            thing.Look.Scale = new Vector3(1, -1, -1);
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.45, 0.5), 0, 255, 0);
            DrawnLevel.AssertColor(level.At(0.55, 0.5), 255, 0, 0);
        }

        // A pane that is turned over in its own plane, and along the way it looks. What is told from the eye is only
        // whether its corners still go clockwise there.
        [TestCase(-1, -1, -1, true)]
        [TestCase(-1, 1, 1, true)]
        [TestCase(1, -1, 1, false)]
        [TestCase(1, 1, -1, false)]
        public void TheFrontIsToldByWhereItsCornersThenAre(float ahead, float aside, float up, bool isSeen)
        {
            Entity thing = level.AddThing(
                MadeUpModel.With(new Pass("red", sides: Sides.Front)), new Vector3(AHEAD, 0, 0));
            level.Draw();
            Assert.That(IsRed(level.Middle));
            thing.Look.Scale = new Vector3(ahead, aside, up);
            level.Draw();
            Assert.That(IsRed(level.Middle), Is.EqualTo(isSeen));
        }

        [Test]
        public void ItIsDrawnAsideByItsOffset()
        {
            Entity thing = level.AddThing(
                MadeUpModel.With(red), new Vector3(AHEAD, 0, 0), new Vector3(0, 0, 90));
            thing.Look.Offset = new Vector3(0, 30, -20);
            level.Draw();
            AssertMiddle(30, -20);
        }

        // ---- What it shows

        [Test]
        public void ItShowsAMomentBetweenTwoFrames()
        {
            var model = new MadeUpModel(Vector3.Zero, new Vector3(0, 40, 0), new Vector3(0, 0, 40));
            model.Add(new Skin(new[] { red }, false));
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 0, 0));
            thing.Look.Moment = new Moment(1);
            AssertPane(40, 0);
            thing.Look.Moment = new Moment(1, 2, 0.25f);
            AssertPane(30, 10);
            thing.Look.Moment = new Moment(0, 1, 0.5f);
            AssertPane(20, 0);
        }

        [Test]
        public void ThingsWithTheSameModelShowDifferentMoments()
        {
            var model = new MadeUpModel(Vector3.Zero, new Vector3(0, 0, 40));
            model.Add(new Skin(new[] { red }, false));
            level.AddThing(model, new Vector3(AHEAD, 50, 0));
            Entity other = level.AddThing(model, new Vector3(AHEAD, -50, 0));
            other.Look.Moment = new Moment(1);
            level.Draw();
            AssertSeen(50, 0, true);
            AssertSeen(50, 40, false);
            AssertSeen(-50, 40, true);
            AssertSeen(-50, 0, false);
        }

        [Test]
        public void AFaceMovesWithItsChannels()
        {
            MadeUpModel model = MadeUpModel.With(red);
            model.HasFace = true;
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 0, 0));
            AssertPane(0, 0);

            // The list stays the same, and only what is in it changes.
            thing.Look.Face[0] = 1f;
            AssertPane(0, MadeUpModel.FACE_LIFT);
            thing.Look.Face[0] = 0.5f;
            AssertPane(0, MadeUpModel.FACE_LIFT / 2);
            thing.Look.Face[0] = 0f;
            AssertPane(0, 0);
        }

        [Test]
        public void ItIsSeenAsSoonAsItsShapeIsInTheView()
        {
            // The thing stands far beside the view, and one frame reaches into it.
            var model = new MadeUpModel(Vector3.Zero, new Vector3(0, -300, 0));
            model.Add(new Skin(new[] { red }, false));
            Entity thing = level.AddThing(model, new Vector3(AHEAD, 300, 0));
            level.Draw();
            Assert.That(level.Count(IsRed), Is.Zero);
            for (int round = 0; round < 3; round++)
            {
                thing.Look.Moment = new Moment(1);
                AssertPane(0, 0);
                thing.Look.Moment = new Moment(0);
                level.Draw();
                Assert.That(level.Count(IsRed), Is.Zero);
                thing.Look.Moment = new Moment(0, 1, 0.99f);
                AssertPane(3, 0);
                thing.Look.Moment = new Moment(0);
                level.Draw();
            }

            // So does a place that brings it in at once.
            thing.PutAt(new Vector3(AHEAD, 0, 0), Vector3.Zero);
            AssertPane(0, 0);
        }

        // ---- What is not drawn

        [Test]
        public void AHiddenThingIsNotDrawn()
        {
            Entity thing = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            thing.Look.IsHidden = true;
            level.Draw();
            Assert.That(level.Count(IsRed), Is.Zero);
            thing.Look.IsHidden = false;
            AssertPane(0, 0);
            thing.Look.IsHidden = true;
            level.Draw();
            Assert.That(level.Count(IsRed), Is.Zero);
        }

        [Test]
        public void TheSightIsAskedForTheBoxOfTheThingAndOneUnitAround()
        {
            Entity thing = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            thing.Lowest = new Vector3(-10, -20, -30);
            thing.Highest = new Vector3(10, 20, 5);
            thing.Look.Scale = new Vector3(2);
            thing.Look.Offset = new Vector3(0, 5, 0);
            level.Level.Ticks = 1;
            thing.MoveTo(new Vector3(AHEAD, 40, 0), new Vector3(0, 45, 0));
            level.Prepare();
            level.Map.AskedBoxes.Clear();
            level.Draw(0.5f);
            (Vector3 lowest, Vector3 highest) = level.Map.AskedBoxes.Last();
            AssertWider(new Vector3(AHEAD, 20, 0) + thing.Lowest - lowest);
            AssertWider(highest - (new Vector3(AHEAD, 20, 0) + thing.Highest));
        }

        [Test]
        public void WhatCannotBeSeenIsNotDrawn()
        {
            level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            level.Map.SeesBox = (lowest, highest) => false;
            level.Draw();
            Assert.That(level.Count(IsRed), Is.Zero);
            level.Map.SeesBox = (lowest, highest) => true;
            AssertPane(0, 0);
        }

        [Test]
        public void TheLeaderIsAlwaysDrawnAndSoIsWhatTheyCarry()
        {
            Entity leader = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 50, 0));
            Entity hat = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 0, 0));
            Entity feather = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, -50, 0));
            hat.Look.SeenWith = leader;
            feather.Look.SeenWith = hat;
            level.Map.SeesBox = (lowest, highest) => false;
            level.Draw();
            Assert.That(level.Count(IsRed), Is.Zero, "Nobody leads yet.");
            level.Level.Leader = leader;
            level.Draw();
            AssertSeen(50, 0, true);
            AssertSeen(0, 0, true);
            AssertSeen(-50, 0, true);
            leader.Look.IsHidden = true;
            level.Draw();
            AssertSeen(50, 0, false);
            AssertSeen(0, 0, true);
        }

        [Test]
        public void InASceneTheLeaderIsSeenAsAllOthersAre()
        {
            Entity leader = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 50, 0));
            Entity hat = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, -50, 0));
            hat.Look.SeenWith = leader;
            level.Level.Leader = leader;
            level.Map.SeesBox = (lowest, highest) => false;
            leader.Take(Driver.Scene);
            Assert.That(level.Draw().Count(IsRed), Is.Zero);
            leader.LetGo(Driver.Scene);
            Assert.That(level.Draw().Count(IsRed), Is.GreaterThan(0));
        }

        [Test]
        public void WhatIsHeldIsSeenWithWhoHoldsIt()
        {
            Entity holder = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, 50, 0));
            Entity held = level.AddThing(MadeUpModel.With(red), new Vector3(AHEAD, -50, 0));
            held.Look.SeenWith = holder;
            level.Map.SeesBox = (lowest, highest) => highest.Y > 0;
            level.Draw();
            AssertSeen(-50, 0, true);
            level.Map.SeesBox = (lowest, highest) => lowest.Y < 0;
            level.Draw();
            AssertSeen(-50, 0, false);

            // Two that hold each other do no harm.
            holder.Look.SeenWith = held;
            level.Draw();
        }

        // The pane reaches 40 units to each side, and the box that is asked for about half as far.
        [TestCase(192, 108, Driver.Scene, 30, true)]
        [TestCase(192, 108, Driver.Scene, 50, false)]
        [TestCase(192, 108, Driver.Walk, 30, false)]
        [TestCase(DrawnLevel.WIDTH, DrawnLevel.HEIGHT, Driver.Scene, 30, false)]
        public void InAWideWindowWhatASceneMovesIsSeenByAllThatIsDrawnOfIt(
            int width, int height, Driver driver, float seenFrom, bool isSeen)
        {
            using var other = new DrawnLevel(width, height);
            var skin = new Skin(new[] { new Pass(other.Paint("red", 255, 0, 0)) }, false);
            other.AddThing(new MadeUpModel().Add(skin, width: 80), new Vector3(AHEAD, 0, 0)).Take(driver);
            other.Map.SeesBox = (lowest, highest) => highest.Y > seenFrom;
            other.Draw();
            Assert.That(other.Count(IsRed) > 0, Is.EqualTo(isSeen));
        }

        private static bool IsRed(Color32 color) => color.r > 128;

        // The pane is 40 wide and 30 high.
        private void AssertPane(float y, float z, float share = 0f)
        {
            level.Draw(share);
            AssertMiddle(y, z);
            AssertSize(40, 30);
        }

        private void AssertMiddle(float y, float z)
        {
            (float left, float right, float top, float bottom) = Rim();
            Assert.That((left + right) / 2, Is.EqualTo(y).Within(1.5f), "to the left");
            Assert.That((top + bottom) / 2, Is.EqualTo(z).Within(1.5f), "upwards");
        }

        private void AssertSize(float width, float height)
        {
            (float left, float right, float top, float bottom) = Rim();
            Assert.That(left - right, Is.EqualTo(width).Within(2.5f), "wide");
            Assert.That(top - bottom, Is.EqualTo(height).Within(2.5f), "high");
        }

        private void AssertSeen(float y, float z, bool isSeen) => Assert.That(
            IsRed(level.At(0.5 - y / 200, 0.5 - z / 150)), Is.EqualTo(isSeen), $"at {y}, {z}");

        private static void AssertWider(Vector3 by)
        {
            foreach (float one in new[] { by.X, by.Y, by.Z })
            {
                Assert.That(one, Is.EqualTo(1f).Within(0.001f));
            }
        }

        // The rim of all that is red, in units a hundred units ahead: +Y is on the left.
        private (float Left, float Right, float Top, float Bottom) Rim()
        {
            int[] across = Enumerable.Range(0, DrawnLevel.WIDTH)
                .Where(column => level.FirstRow(column, IsRed) < DrawnLevel.HEIGHT).ToArray();
            int[] down = Enumerable.Range(0, DrawnLevel.HEIGHT)
                .Where(row => across.Any(column => IsRed(level.At(column, row)))).ToArray();
            Assert.That(across, Is.Not.Empty, "Nothing is seen.");
            const float UNIT = 200f / DrawnLevel.WIDTH;
            return (100 - across.First() * UNIT, 100 - (across.Last() + 1) * UNIT, 75 - down.First() * UNIT,
                75 - (down.Last() + 1) * UNIT);
        }
    }
}

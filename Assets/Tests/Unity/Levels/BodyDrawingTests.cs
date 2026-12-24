using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Doors, lifts and what is not drawn: spec.md, 7 and 8.</summary>
    public sealed class BodyDrawingTests
    {
        // The door stands across the view, 40 units wide and 30 high, a hundred units ahead of the eye.
        private static readonly Vector3 LOWEST = new Vector3(100, -20, -15);
        private static readonly Vector3 HIGHEST = new Vector3(100, 20, 15);

        private DrawnLevel level;
        private int body;
        private Entity door;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            body = level.Map.AddBody(LOWEST, HIGHEST);
            level.Map.Add(DrawnLevel.Look(level.Paint("red", 255, 0, 0)), DrawnLevel.Wall(100, 20, -20, 15, -15),
                body: body);
            door = level.AddThing(body);
        }

        [TearDown]
        public void End() => level.Dispose();

        [Test]
        public void ADoorStandsWhereItsThingIs()
        {
            AssertDoor(0, 0);
            door.PutAt(new Vector3(0, 50, 30), Vector3.Zero);
            AssertDoor(50, 30);
        }

        [Test]
        public void BetweenTwoTicksItIsOnItsWay()
        {
            level.Level.Ticks = 1;
            door.PutAt(Vector3.Zero, Vector3.Zero);
            level.Level.Ticks = 2;
            door.MoveTo(new Vector3(0, 40, 0), Vector3.Zero);
            AssertDoor(10, 0, 0.25f);
            AssertDoor(30, 0, 0.75f);
            level.Level.Ticks = 3;
            AssertDoor(40, 0, 0.25f);
        }

        // About (0, 0, 0), a hundred units before the door: it goes round the eye.
        [TestCase(0, 20, 0, 36.4f, 0)]
        [TestCase(-10, 0, 0, 0, 17.6f)]
        [TestCase(10, 0, 0, 0, -17.6f)]
        [TestCase(0, -10, 0, -17.6f, 0)]
        public void ItIsTurnedAboutTheMiddleOfTheMap(float pitch, float yaw, float roll, float y, float z)
        {
            door.PutAt(Vector3.Zero, new Vector3(pitch, yaw, roll));
            level.Draw();
            DrawnLevel.AssertColor(level.At(0.5 - y / 200, 0.5 - z / 150), 255, 0, 0);
            (float middleY, float middleZ) = MiddleOfRed();
            Assert.That(middleY, Is.EqualTo(y).Within(2.5f));
            Assert.That(middleZ, Is.EqualTo(z).Within(2.5f));
        }

        [Test]
        public void APositiveRollPutsItsLeftSideUp()
        {
            door.PutAt(Vector3.Zero, new Vector3(0, 0, 90));
            level.Draw();

            // It is 40 high and 30 wide now.
            Assert.That(level.At(0.5, 0.5 - 18 / 150.0).r, Is.EqualTo(255));
            Assert.That(level.At(0.5 - 18 / 200.0, 0.5).r, Is.Zero);
            door.PutAt(Vector3.Zero, new Vector3(0, 0, 30));
            level.Draw();
            Assert.That(level.At(0.5 - 15 / 200.0, 0.5 - 11 / 150.0).r, Is.EqualTo(255), "left and up");
            Assert.That(level.At(0.5 - 15 / 200.0, 0.5 + 11 / 150.0).r, Is.Zero, "left and down");
        }

        [Test]
        public void RollComesBeforePitchAndYaw()
        {
            // Rolled by 90 degrees it is 40 high; then it is turned to the left.
            door.PutAt(Vector3.Zero, new Vector3(0, 20, 90));
            level.Draw();
            Assert.That(level.At(0.5 - 36.4 / 200, 0.5 - 17 / 150.0).r, Is.EqualTo(255));
            Assert.That(level.At(0.5 - 36.4 / 200, 0.5 + 17 / 150.0).r, Is.EqualTo(255));
        }

        [Test]
        public void PitchComesBetweenRollAndYaw()
        {
            // Rolled in its place, then lifted by 20 degrees, then turned by 15 to the left, all about the eye.
            door.PutAt(Vector3.Zero, new Vector3(-20, 15, 90));
            level.Draw();
            Assert.That(level.At(0.366, 0.25).r, Is.EqualTo(255));
            Assert.That(level.Middle.r, Is.Zero, "as if roll came after pitch");
            Assert.That(level.At(0.68, 0.31).r, Is.Zero, "as if yaw came first");
        }

        [Test]
        public void ItTurnsTheShorterWayRound()
        {
            door.PutAt(Vector3.Zero, new Vector3(0, 350, 0));
            level.Level.Ticks = 1;
            door.MoveTo(Vector3.Zero, new Vector3(0, 10, 0));
            level.Draw(0.5f);
            Assert.That(Math.Abs(MiddleOfRed().Y), Is.LessThan(2.5f));
        }

        [Test]
        public void ItIsDrawnWhileAThingHasItAndIsNotHidden()
        {
            AssertDoor(0, 0);
            door.Look.IsHidden = true;
            AssertNoDoor();
            door.Look.IsHidden = false;
            AssertDoor(0, 0);
            door.Look.Body = 0;
            AssertNoDoor();
            Entity other = level.AddThing(body);
            other.PutAt(new Vector3(0, 30, 0), Vector3.Zero);
            AssertDoor(30, 0);
            level.Level.Remove(other);
            AssertNoDoor();
        }

        [Test]
        public void ABodyThatNobodyHasIsNotDrawn()
        {
            int second = level.Map.AddBody(LOWEST, HIGHEST);
            level.Map.Add(DrawnLevel.Look(level.Paint("green", 0, 255, 0)), DrawnLevel.Wall(90, 60, 30), body: second);
            level.Draw();
            Assert.That(level.Count(color => color.g > 0), Is.Zero);
        }

        [Test]
        public void TwoDoorsWithTheSamePictureMoveEachByItself()
        {
            int second = level.Map.AddBody(LOWEST, HIGHEST);
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(100, 20, -20, 15, -15), body: second);
            level.AddThing(second).PutAt(new Vector3(0, 60, 0), Vector3.Zero);
            door.PutAt(new Vector3(0, -60, 0), Vector3.Zero);
            level.Draw();
            Assert.That(level.At(0.2, 0.5).r, Is.EqualTo(255));
            Assert.That(level.At(0.5, 0.5).r, Is.Zero);
            Assert.That(level.At(0.8, 0.5).r, Is.EqualTo(255));
        }

        [Test]
        public void AGlassDoorIsSortedByWhereItStands()
        {
            level.Paint("red glass", 255, 0, 0, 128);
            level.Paint("green glass", 0, 255, 0, 128);
            int glass = level.Map.AddBody(new Vector3(60, -20, -15), new Vector3(60, 20, 15));
            level.Map.Add(DrawnLevel.Look("green glass", Overdue.Maps.Cover.SeeThrough), DrawnLevel.Wall(80));
            level.Map.Add(
                DrawnLevel.Look("red glass", Overdue.Maps.Cover.SeeThrough), DrawnLevel.Wall(60), body: glass);
            Entity pane = level.AddThing(glass);
            door.Look.IsHidden = true;
            DrawnLevel.AssertColor(level.Draw().Middle, 128, 64, 0, 3, "the red one before the green one");
            pane.PutAt(new Vector3(35, 0, 0), Vector3.Zero);
            DrawnLevel.AssertColor(level.Draw().Middle, 64, 128, 0, 3, "the red one behind the green one");
        }

        [Test]
        public void AFaceOfTheWorldThatCannotBeSeenIsNotDrawn()
        {
            level.Paint("green", 0, 255, 0);
            var left = level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(110, 110, 60), body: 0);
            level.Map.Add(DrawnLevel.Look("green"), DrawnLevel.Wall(110, -60, -110), body: 0);
            level.Map.Unseen.Add(left.Number);
            level.Level.OpenPassages.Add(3);
            level.Shown.Eye = new Eye(new Vector3(1, 0, 0), Vector3.Zero, 90);
            level.Draw();
            Assert.That(level.At(0.1, 0.5).g, Is.Zero);
            Assert.That(level.At(0.9, 0.5).g, Is.EqualTo(255));
            Assert.That(level.Map.LookedFrom, Is.EqualTo(new Vector3(1, 0, 0)));
            Assert.That(level.Map.LookedThrough, Is.EquivalentTo(new[] { 3 }));

            level.Map.Unseen.Clear();
            level.Draw();
            Assert.That(level.At(0.1, 0.5).g, Is.EqualTo(255));
        }

        [Test]
        public void ABodyIsAskedForByItsBoxAsItStands()
        {
            door.PutAt(new Vector3(0, 40, 0), Vector3.Zero);
            level.Draw();
            AssertAskedFor(new Vector3(100, 20, -15), new Vector3(100, 60, 15));

            // On its way to the other side, and three quarters of it.
            level.Level.Ticks = 1;
            door.MoveTo(new Vector3(0, -40, 0), Vector3.Zero);
            level.Draw(0.75f);
            AssertAskedFor(new Vector3(100, -40, -15), new Vector3(100, 0, 15));

            // Turned by a quarter it reaches from -20 to 20 along X, at 140 along Y, where the eye looks then.
            door.PutAt(new Vector3(0, 40, 0), new Vector3(0, 90, 0));
            level.Shown.Eye = new Eye(Vector3.Zero, new Vector3(0, 90, 0), 90);
            level.Draw();
            AssertAskedFor(new Vector3(-20, 140, -15), new Vector3(20, 140, 15));
        }

        [Test]
        public void ABodyThatCannotBeSeenIsNotDrawn()
        {
            level.Map.SeesBox = (lowest, highest) => highest.Y > 30;
            AssertNoDoor();
            door.PutAt(new Vector3(0, 40, 0), Vector3.Zero);
            AssertDoor(40, 0);
        }

        // By 1 to 8 units more on every side.
        private void AssertAskedFor(Vector3 lowest, Vector3 highest)
        {
            (Vector3 Lowest, Vector3 Highest) asked = level.Map.AskedBoxes.Distinct().Single();
            level.Map.AskedBoxes.Clear();
            Vector3 below = lowest - asked.Lowest;
            Vector3 above = asked.Highest - highest;
            foreach (float more in new[] { below.X, below.Y, below.Z, above.X, above.Y, above.Z })
            {
                Assert.That(more, Is.InRange(0.99f, 8.01f), $"{asked}");
            }
        }

        private void AssertNoDoor() => Assert.That(level.Draw().Count(color => color.r > 0), Is.Zero);

        // Where its middle has to be.
        private void AssertDoor(float y, float z, float share = 0f)
        {
            level.Draw(share);
            (float middleY, float middleZ) = MiddleOfRed();
            Assert.That(middleY, Is.EqualTo(y).Within(1.3f));
            Assert.That(middleZ, Is.EqualTo(z).Within(1.3f));
            Assert.That(level.Count(color => color.r > 128), Is.EqualTo(32 * 24).Within(60), "its size");
        }

        // As if all lay a hundred units ahead.
        private (float Y, float Z) MiddleOfRed()
        {
            var places = Enumerable.Range(0, DrawnLevel.WIDTH * DrawnLevel.HEIGHT)
                .Select(at => (Across: at % DrawnLevel.WIDTH, Down: at / DrawnLevel.WIDTH))
                .Where(pixel => level.At(pixel.Across, pixel.Down).r > 128).ToArray();
            Assert.That(places, Is.Not.Empty, "There is no door.");
            return ((float)(100 - (places.Average(pixel => pixel.Across) + 0.5) * 1.25),
                (float)(75 - (places.Average(pixel => pixel.Down) + 0.5) * 1.25));
        }
    }
}

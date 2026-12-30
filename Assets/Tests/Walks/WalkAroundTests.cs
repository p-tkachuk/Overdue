using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How he gets by others, round walls, and out of where he is stuck.</summary>
    [TestFixture]
    internal sealed class WalkAroundTests
    {
        private static readonly Vector3 FAR = new Vector3(900f, 0f, 20f);

        private static Street Along(Vector3? far = null)
        {
            var street = new Street();
            street.AddCorner("far", far ?? FAR, "target", "home", "touchconsole", "there");
            street.AddCorner("home", Vector3.Zero, "target", "far");
            return street;
        }

        // Walls on three sides, and the corner "far" behind two of them.
        private static Street Yard(float width)
        {
            var street = new Street();
            street.AddCorner("far", new Vector3(-200f, 300f, 20f), "target", "home");
            street.AddCorner("home", new Vector3(-1500f, 300f, 0f), "target", "far");
            street.Build(new Vector3(-60f, -600f, 0f), new Vector3(-40f, 100f, 100f));
            street.Build(new Vector3(-60f, 80f, 0f), new Vector3(width + 20f, 100f, 100f));
            street.Build(new Vector3(width, -600f, 0f), new Vector3(width + 20f, 100f, 100f));
            return street;
        }

        private static int TicksToTheCorner(Street street, int atMost = 300)
        {
            street.Enter();
            return street.Until(() => street.Requests.Asked.Contains("line there"), atMost);
        }

        [Test]
        public void HeGoesRoundWhoStandsInHisWay()
        {
            Street street = Along();
            Entity other = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            List<Vector3> places = street.Watch(who, 140);
            Assert.That(street.Requests.Asked, Is.Not.Empty, "He has got there.");
            Assert.That(places.Min(place => place.Y), Is.LessThan(-30f), "On his right.");
            Assert.That(places.Any(place => MathF.Abs(place.X - other.Place.X) < 32f && MathF.Abs(place.Y) < 32f),
                Is.False, "Not through him.");
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(8.1f), "He never jumps.");
        }

        [Test]
        public void TwoWhoMeetPassEachOther()
        {
            Street street = Along();
            Entity one = street.AddWalker("far", Vector3.Zero);
            Entity other = street.AddWalker("home", new Vector3(600f, 0f, 0f));
            street.Enter();
            for (int tick = 0; tick < 75; tick++)
            {
                street.Pass();
                Vector3 apart = Vector3.Abs(one.Place - other.Place);
                Assert.That(MathF.Max(apart.X, apart.Y), Is.GreaterThanOrEqualTo(32f), $"tick {tick}");
            }

            Assert.That(one.Place.X, Is.GreaterThan(other.Place.X + 100f));
        }

        [Test]
        public void HeVeersBeforeHeIsThere()
        {
            Street street = Along();
            street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Place.Y < -0.5f, 60);
            Assert.That(300f - who.Place.X, Is.InRange(84f, 105f), "64 units, and the half of two and a wider box.");
        }

        [Test]
        public void FromRestHeGoesToHisRight()
        {
            Street street = Along();
            street.AddSomebody(null, new Vector3(45f, 0f, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Pass();
            Assert.That(who.Place.X, Is.Zero.Within(0.1f));
            Assert.That(who.Place.Y, Is.EqualTo(-4f).Within(0.05f));
        }

        [Test]
        public void InANarrowLaneHeDoesNotVeer()
        {
            Street street = Along();
            street.Build(new Vector3(-100f, 20f, 0f), new Vector3(800f, 50f, 100f));
            street.Build(new Vector3(-100f, -50f, 0f), new Vector3(800f, -20f, 100f));
            street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            int before = street.Until(() =>
            {
                Assert.That(who.Place.Y, Is.Zero.Within(4.1f));
                return who.Walk.Refused > 0;
            });
            Assert.That(who.Place.X, Is.InRange(255f, 268.1f));
            Assert.That(before, Is.LessThan(38));
        }

        [Test]
        public void HeScrapesAlongAWall()
        {
            Street street = Along(new Vector3(900f, 6f, 20f));
            street.Build(new Vector3(100f, 17f, 0f), new Vector3(700f, 50f, 100f));
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 180);
            Assert.That(street.Requests.Asked, Is.Not.Empty, "He has got there.");
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(8.1f), "On his feet.");
        }

        [TestCase(-42f)]
        [TestCase(42f)]
        public void WhoStandsBesideHisWayIsNotInIt(float beside)
        {
            Street street = Along();
            street.AddSomebody(null, new Vector3(300f, beside, 0f));
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 60);
            Assert.That(places.All(place => MathF.Abs(place.Y) < 0.1f), Is.True);
        }

        // Somebody 4 or 9 units off, beside him or behind him.
        [TestCase(0f, 36f, true)]
        [TestCase(0f, -36f, true)]
        [TestCase(-36f, 0f, true)]
        [TestCase(0f, 41f, false)]
        [TestCase(-41f, 0f, false)]
        public void HeVeersForWhoIsRightBesideHim(float ahead, float beside, bool veers)
        {
            Street street = Along();
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.AddSomebody(null, new Vector3(ahead, beside, 0f));
            street.Pass();
            Assert.That(Street.Apart(who.Angles.Y, veers ? 270f : 0f), Is.LessThan(1f));
        }

        [Test]
        public void SomePassThroughOthers()
        {
            Street street = Along();
            street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            who.Walk.PassesOthers = true;
            for (int tick = 0; tick < 60; tick++)
            {
                street.Pass();
                Assert.That(who.Place.Y, Is.Zero.Within(0.1f));
                Assert.That(who.Walk.Refused, Is.Zero);
            }

            Assert.That(who.Place.X, Is.InRange(400f, 500f));
        }

        [TestCase(100f)]
        [TestCase(-60f)]
        public void HeGoesRoundAWall(float end)
        {
            Street street = Along();
            street.Build(new Vector3(400f, end - 200f, 0f), new Vector3(432f, end, 100f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            who.PutAt(who.Place, new Vector3(0f, 20f, 0f));
            Assert.That(TicksToTheCorner(street), Is.LessThan(180), "900 units, 113 ticks straight on.");
        }

        [Test]
        public void HeGoesAlongAWallThatIsAslant()
        {
            Street street = Along(new Vector3(700f, 500f, 0f));
            street.Build(new Vector3(0f, 40f, 0f), new Vector3(500f, 200f, 100f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            List<Vector3> places = street.Watch(who, 170);
            Assert.That(street.Requests.Asked, Is.Not.Empty, "He has got there.");
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(8.1f), "On his feet.");
        }

        // The time is for going to and fro twice.
        [TestCase(300f, -300f)]
        [TestCase(300f, -100f)]
        [TestCase(700f, -300f)]
        [TestCase(700f, -100f)]
        [TestCase(1500f, -300f)]
        [TestCase(1500f, -100f)]
        public void InAYardHeDoesNotGoToAndFroForGood(float width, float y)
        {
            Street street = Yard(width);
            Entity who = street.AddWalker("far", new Vector3(width - 100f, y, 0f));
            int most = 250 + (int)(width / 2f);
            for (int tick = 0; tick < most && Street.Between(who.Place, new Vector3(-200f, 300f, 0f)) > 40f; tick++)
            {
                street.Pass();
            }

            Assert.That(Street.Between(who.Place, new Vector3(-200f, 300f, 0f)), Is.LessThan(40f),
                $"On foot or put there, after {most} ticks.");
        }

        // The same yard with two in it, who meet each other as they go to and fro.
        [TestCase(300f, 100f, 0f)]
        [TestCase(700f, 540f, -400f)]
        [TestCase(1100f, 60f, -200f)]
        [TestCase(1500f, 60f, -400f)]
        public void TwoInAYardDoNotGoToAndFroForGood(float width, float x, float y)
        {
            Street street = Yard(width);
            var inIt = new List<Entity>
            {
                street.AddWalker("far", new Vector3(width - 100f, -300f, 0f)),
                street.AddWalker("far", new Vector3(x, y, 0f)),
            };
            int most = 500 + (int)width;
            for (int tick = 0; tick < most && inIt.Count > 0; tick++)
            {
                street.Pass();
                inIt.RemoveAll(one => one.Walk.Corner.Words["targetname"] != "far");
            }

            Assert.That(inIt, Is.Empty, $"Both have been at the corner after {most} ticks.");
        }

        [Test]
        public void AWallBesideHisWayDoesNotTurnHim()
        {
            Street street = Along();
            street.Build(new Vector3(-100f, 18f, 0f), new Vector3(800f, 50f, 100f));
            street.Build(new Vector3(-100f, -50f, 0f), new Vector3(800f, -18f, 100f));
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 90);
            Assert.That(places.All(place => MathF.Abs(place.Y) < 0.1f), Is.True);
            Assert.That(places.Last().X, Is.GreaterThan(690f));
        }

        [Test]
        public void AWallBehindHisCornerDoesNotTurnHim()
        {
            var street = new Street();
            street.AddCorner("here", new Vector3(300f, 0f, 0f), "target", "home", "wait", "1");
            street.AddCorner("home", Vector3.Zero, "target", "here");
            street.Build(new Vector3(318f, -200f, 0f), new Vector3(330f, 200f, 100f));
            Entity who = street.AddWalker("here", Vector3.Zero);
            who.PutAt(who.Place, new Vector3(0f, 1f, 0f));
            street.Enter();
            street.Until(() =>
            {
                Assert.That(who.Place.Y, Is.Zero.Within(0.2f));
                return who.Walk.StandsUntil > 0;
            }, 50);
        }

        // The corner hangs right over a thing as high as a table, less than its reach behind the front.
        [TestCase(-60f)]
        [TestCase(0f)]
        [TestCase(75f)]
        public void WhoseCornerIsOnAThingStopsBeforeItAndIsNotPutOnIt(float y)
        {
            var street = new Street();
            street.AddCorner("here", new Vector3(316f, 20f, 50f), "target", "home", "wait", "1");
            street.AddCorner("home", Vector3.Zero, "target", "here");
            street.Build(new Vector3(310f, -150f, 0f), new Vector3(360f, 150f, 48f));
            Entity who = street.AddWalker("here", new Vector3(0f, y, 0f));
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0, 60);
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.01f), "On the floor.");
            Assert.That(who.Place.X, Is.InRange(286f, 294f), "Before it.");
        }

        // From before the fence it is less than its reach to the corner. The fence ends at 80.
        [TestCase(8f, "0")]
        [TestCase(8f, "1")]
        [TestCase(Street.HALF_WIDTH, "0")]
        public void WhoseCornerIsRightBehindAThinFenceGoesRoundIt(float halfWidth, string wait)
        {
            var street = new Street();
            street.AddCorner("here", new Vector3(314f, 0f, 0f), "target", "home", "wait", wait);
            Entity home = street.AddCorner("home", new Vector3(500f, 0f, 0f), "target", "here");
            street.Build(new Vector3(300f, -400f, 0f), new Vector3(304f, 80f, 100f));
            Entity who = street.AddWalker("here", Vector3.Zero);
            who.Lowest = new Vector3(-halfWidth, -halfWidth, 0f);
            who.Highest = new Vector3(halfWidth, halfWidth, 64f);
            street.Enter();
            street.Until(() => who.Walk.Corner == home, 100);
            Assert.That(who.Place.X, Is.GreaterThan(304f), "Behind the fence.");
        }

        [Test]
        public void WhoIsShutInAppearsAtHisCorner()
        {
            Street street = Along();
            foreach (int side in new[] { -1, 1 })
            {
                street.Build(new Vector3(side * 25f - 8f, -33f, 0f), new Vector3(side * 25f + 8f, 33f, 100f));
                street.Build(new Vector3(-33f, side * 25f - 8f, 0f), new Vector3(33f, side * 25f + 8f, 100f));
            }

            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            int refusedAt = street.Until(() => who.Walk.Refused > 0, 40);
            int ticks = street.Until(() => who.Place.X > 100f, 60);
            Assert.That(ticks, Is.InRange(10, 14), $"after tick {refusedAt}");
            Assert.That(Street.Between(who.Place, FAR), Is.LessThan(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.01f));
            Assert.That(who.PlaceBefore, Is.EqualTo(who.Place), "Nobody sees him go there.");
            Assert.That(who.Walk.Refused, Is.Zero);
            street.Pass();
            Assert.That(street.Requests.Asked, Is.Not.Empty);
        }

        [Test]
        public void AStepThatHeTakesEndsTheCount()
        {
            Street street = Along();
            Entity gate = street.AddBody("func_plat", new Vector3(100f, -100f, 0f), new Vector3(116f, 100f, 100f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Walk.Refused == 6, 60);
            float there = who.Place.X;
            gate.PutAt(new Vector3(0f, 0f, 500f), Vector3.Zero);
            street.Pass(2);
            Assert.That(who.Walk.Refused, Is.Zero);
            Assert.That(who.Place.X, Is.InRange(there + 1f, there + 17f));
        }

        [Test]
        public void WhereTheCornerIsTakenHeAppearsBesideIt()
        {
            Street street = Along(new Vector3(900f, 0f, 30f));
            street.AddBody("func_plat", new Vector3(100f, -900f, 0f), new Vector3(116f, 900f, 100f));
            street.Build(new Vector3(895f, -4f, 0f), new Vector3(905f, 4f, 100f));
            Entity who = street.AddWalker("far", Vector3.Zero, 32f);
            street.Enter();
            street.Until(() => who.Place.X > 300f, 200);
            Assert.That(Street.Between(who.Place, FAR), Is.InRange(23.9f, 32.1f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.01f));
        }

        [Test]
        public void WhereNothingLiesLowerThanTheCornerHeStaysWhereHeIs()
        {
            Street street = Along(new Vector3(900f, 0f, Street.OVER));
            street.AddBody("func_plat", new Vector3(100f, -900f, 0f), new Vector3(116f, 900f, 100f));
            street.Build(new Vector3(895f, -4f, 0f), new Vector3(905f, 4f, 100f));
            Entity who = street.AddWalker("far", Vector3.Zero, 32f);
            street.Pass(60);
            Assert.That(who.Place.X, Is.LessThan(100f));
            Assert.That(who.Walk.Refused, Is.GreaterThan(24), "He tries on.");
        }
    }
}

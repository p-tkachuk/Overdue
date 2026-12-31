using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A net of 21 by 25 cells whose borders are at multiples of 32, and a wall across it with one gap, which is at the
    /// cells from 96 to 128. Middles of cells are at 16, 48, 80 and so on.
    /// </summary>
    public class NetTests
    {
        private static readonly Vector3 HERE = new Vector3(16f, 16f, 0f);
        private static readonly Vector3 THERE = new Vector3(310f, 20f, 0f);

        [Test]
        public void HeGoesThroughTheGapAndEndsInTheMiddleOfTheCell()
        {
            Street street = Room();
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 90f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);

            List<Vector3> places = Watch(street, who, 90);

            Assert.That(InTheGap(places), Is.All.InRange(100f, 124f));
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(12f));
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
            Assert.That(who.Place.Y, Is.EqualTo(16f).Within(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.2f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(0.01f));
            Assert.That(who.Walk.IsOnWay, Is.False);
            Assert.That(who.Walk.Finished, Is.EqualTo(1));

            // Nine cells to the side, of which he goes at most a few straight up or down.
            Assert.That(places.Count, Is.InRange(40, 66));
        }

        [Test]
        public void WhereNothingIsInTheWayHeGoesSlantwiseFirst()
        {
            Street street = Room(hasWall: false);
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(new Vector3(304f, 112f, 0f), 0f));
            List<Vector3> places = Watch(street, who, 60);
            var turn = new Vector3(112f, 112f, 0f);
            Assert.That(places.Min(place => Street.Between(place, turn)), Is.LessThan(8f));
            Assert.That(
                places.Where(place => place.X > 120f).Select(place => place.Y), Is.All.EqualTo(112f).Within(1f));
        }

        [Test]
        public void OnAWayHeWalksThroughPeople()
        {
            Street street = Room();
            street.AddSomebody(null, new Vector3(168f, 112f, 0f));
            street.AddSomebody(null, new Vector3(112f, 112f, 0f));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 90f));
            Assert.That(Watch(street, who, 90).Count, Is.InRange(40, 66));
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void UnderAnArchGoesOnlyWhoLooksForTheLowestFloor(bool isLowest, bool hasWay)
        {
            var street = new Street();
            string[] words = isLowest ? new[] { "lowest", "1" } : Array.Empty<string>();
            street.AddNet(
                new Vector3(0f, 0f, 32f), new Vector3(-128f, -64f, -32f), new Vector3(384f, 64f, 128f), words);
            street.Build(new Vector3(160f, -400f, 80f), new Vector3(192f, 400f, 100f));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.EqualTo(hasWay));
        }

        [TestCase(10f, true)]
        [TestCase(20f, false)]
        public void OverAStepOfHalfACellThereIsNoWay(float height, bool hasWay)
        {
            Street street = Room(hasWall: false);
            street.Build(new Vector3(160f, -500f, -10f), new Vector3(224f, 500f, height));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.EqualTo(hasWay));
            if (hasWay)
            {
                List<Vector3> places = Watch(street, who, 90);
                Assert.That(places.Max(place => place.Z), Is.EqualTo(height + Street.OVER).Within(0.2f));
                Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.2f));
            }
        }

        // A slope of two cells, and what is behind it as high as its end. Both floors are 12 apart, or 20.
        [TestCase(24f, true)]
        [TestCase(40f, false)]
        public void UpASlopeThereIsAWayWhereTheFloorsAreNear(float height, bool hasWay)
        {
            Street street = Room(hasWall: false);
            street.Build(MadeUpSolids.Ramp(new Vector3(160f, -500f, 0f), new Vector3(224f, 500f, height)));
            street.Build(new Vector3(224f, -500f, 0f), new Vector3(600f, 500f, height));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE + new Vector3(0f, 0f, height), 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.EqualTo(hasWay));
        }

        [TestCase(Matter.PlayerFence)]
        [TestCase(Matter.CharacterFence)]
        [TestCase(Matter.Window)]
        public void FencesAreInTheWayToo(Matter matter)
        {
            Street street = Room(hasWall: false);
            street.Build(new Vector3(160f, -500f, -10f), new Vector3(176f, 96f, 200f), matter);
            street.Build(new Vector3(160f, 128f, -10f), new Vector3(176f, 501f, 200f), matter);
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            List<Vector3> places = Watch(street, who, 90);
            Assert.That(InTheGap(places), Is.All.InRange(100f, 124f));
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        [TestCase(0f, 0f, true)]
        [TestCase(0f, -48f, true)]
        [TestCase(0f, -52f, false)]
        [TestCase(186f, 0f, true)]
        [TestCase(206f, 0f, false)]
        [TestCase(700f, 0f, false)]
        public void BothPlacesHaveToBeInTheNet(float aside, float higher, bool hasWay)
        {
            // The box of the net begins at 0, and its own place may be anywhere.
            Street street = Room();
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE + new Vector3(aside, 0f, higher + 32f), 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.EqualTo(hasWay));
        }

        [Test]
        public void ADoorThatOpensForHimIsNotInTheWayButHoldsHimUp()
        {
            Street street = Room();
            Entity door = street.AddBody(
                "func_door", new Vector3(160f, 96f, 0f), new Vector3(176f, 128f, 200f), "sequence", "9999:9999");
            long opens = 0;
            street.Movers.WhenUsed = _ => opens = opens == 0 ? street.Level.Ticks + 6 : opens;
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            for (int tick = 0; tick < 120 && who.Walk.Errand != null; tick++)
            {
                door.Stops = opens != 0 && street.Level.Ticks >= opens ? Stops.Nothing : Stops.Body;
                street.Pass();
                Assert.That(door.Stops == Stops.Nothing || who.Place.X < 150f, Is.True, $"at {who.Place}");
            }

            Assert.That(who.Walk.Errand, Is.Null);
            Assert.That(street.Movers.Used, Does.Contain((door, who)));
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        [Test]
        public void AnOpenDoorDoesNotHoldHimUp()
        {
            Street street = Room();
            Entity door = street.AddBody(
                "func_door", new Vector3(160f, 96f, 0f), new Vector3(176f, 128f, 200f), "sequence", "9999:9999");
            door.Mover = new Motion { Stage = Stage.Away };
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            street.Until(() => who.Walk.Errand == null, 100);
            Assert.That(street.Movers.Used, Is.Empty);
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        [TestCase("32", true)]
        [TestCase("16", false)]
        public void APathNeedsCellsAsWideAsHeIs(string cell, bool hasWay)
        {
            Street street = Room(cell);
            Entity first = street.AddCorner("c0", new Vector3(16f, 16f, 20f), "target", "c1");
            Entity second = street.AddCorner("c1", new Vector3(304f, 16f, 20f), "target", "c0");
            Entity who = street.AddWalker("c0", HERE);
            street.Pass(2);
            Assert.That(who.Walk.Corner, Is.SameAs(second));
            Assert.That(who.Walk.IsOnWay, Is.EqualTo(hasWay));
            if (hasWay)
            {
                Assert.That(who.Walk.TurnsBackTo, Is.Not.Null);
                var places = new List<Vector3>();
                street.Until(() =>
                {
                    places.Add(who.Place);
                    return who.Walk.Corner == first;
                });
                Assert.That(InTheGap(places), Is.All.InRange(100f, 124f));
                Assert.That(who.Walk.TurnsBackTo == null || who.Walk.IsOnWay, Is.True);
            }
        }

        [Test]
        public void AnErrandTakesAlsoSmallCells()
        {
            Street street = Room("16");
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(new Vector3(308f, 20f, 0f), 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            Watch(street, who, 120);
            Assert.That(Street.Between(who.Place, new Vector3(312f, 24f, 0f)), Is.LessThan(0.01f));
        }

        [Test]
        public void ARunnerOverSmallCellsComesNoFartherThanHeRuns()
        {
            Street street = Room("8");
            Entity who = street.AddSomebody(null, HERE);
            Errand errand = To(new Vector3(308f, 20f, 0f), 0f);
            errand.IsRunning = true;
            street.Run.Send(who, errand);
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            List<Vector3> places = Watch(street, who, 80);
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(24.1f));
            Assert.That(places.Count, Is.LessThan(45), "He runs, and does not walk.");
            Assert.That(Street.Between(who.Place, new Vector3(308f, 20f, 0f)), Is.LessThan(0.01f));
        }

        [Test]
        public void ForTheLeaderANetIsLaidWhereTheMapHasNone()
        {
            var street = new Street();
            BuildWall(street);
            Entity leader = street.AddLeader(HERE);
            street.HaveLeader();
            Entity other = street.AddSomebody(null, HERE + new Vector3(0f, -100f, 0f));
            street.Run.Send(other, To(THERE + new Vector3(0f, -100f, 0f), 0f));
            street.Pass();
            Assert.That(other.Walk.IsOnWay, Is.False);
            street.Run.Send(leader, To(THERE, 90f));
            street.Pass();
            Assert.That(leader.Walk.IsOnWay, Is.True);
            List<Vector3> places = Watch(street, leader, 100);
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(12f));
            Assert.That(Street.Between(leader.Place, THERE), Is.LessThan(23f));
            Assert.That(Street.Apart(leader.Angles.Y, 90f), Is.LessThan(0.01f));
        }

        [Test]
        public void NoneIsLaidForHimInABattle()
        {
            var street = new Street();
            BuildWall(street);
            Entity leader = street.AddLeader(HERE);
            street.HaveLeader();
            Errand errand = To(THERE, 90f);
            errand.IsStraight = true;
            street.Run.Send(leader, errand);
            street.Pass();
            Assert.That(leader.Walk.IsOnWay, Is.False);
        }

        [Test]
        public void WhoIsSentStraightTakesNoWayThroughIt()
        {
            Street street = Room();
            Entity who = street.AddSomebody(null, HERE);
            Errand errand = To(THERE, 90f);
            errand.IsStraight = true;
            errand.Reach = 16f;
            street.Run.Send(who, errand);
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.False);

            List<Vector3> places = Watch(street, who, 60);

            Assert.That(places.Select(place => place.Y), Is.All.InRange(15f, 21f), "He goes through the wall.");
            Assert.That(Street.Between(who.Place, THERE), Is.LessThan(0.01f), "He is put on the place itself.");
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(0.01f));
        }

        [Test]
        public void WithoutAWayHeGoesStraightThere()
        {
            Street street = Room(gapTo: 500f);
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE + new Vector3(0f, 0f, 10f), 90f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.False);
            Assert.That(Street.Apart(who.Angles.Y, 0f), Is.LessThan(3f));
            Assert.That(who.Place.X, Is.GreaterThan(19f));
        }

        [TestCase(100f, 216f)]
        [TestCase(96f, 208f)]
        public void ANumberThatIsNoMultipleIsMovedAwayFromNothing(float place, float ends)
        {
            var street = new Street();
            street.AddNet(new Vector3(place, 0f, 32f), new Vector3(-128f, -64f, -32f), new Vector3(256f, 64f, 64f));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(new Vector3(205f, 16f, 0f), 0f));
            Watch(street, who, 60);
            Assert.That(who.Place.X, Is.EqualTo(ends).Within(0.01f));
        }

        [Test]
        public void ACellIsLookedAtWhenASearchComesToItAndOnce()
        {
            Street street = Room();
            Entity who = street.AddSomebody(null, HERE);
            street.Enter();
            Assert.That(street.Space.Moves, Is.LessThan(20));
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(street.Space.Moves, Is.LessThan(21 * 25 * 14));
            street.Until(() => who.Walk.Errand == null);

            street.Run.Send(who, To(HERE, 0f));
            street.Pass();
            street.Until(() => who.Walk.Errand == null);
            who.PutAt(HERE, Vector3.Zero);
            street.Run.Send(who, To(THERE, 0f));
            int before = street.Space.Moves;
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            Assert.That(street.Space.Moves - before, Is.LessThan(60));
        }

        // How far to the side he was while his box was in the wall.
        private static float[] InTheGap(IEnumerable<Vector3> places) =>
            places.Where(place => place.X > 150f && place.X < 186f).Select(place => place.Y).ToArray();

        private static Street Room(string cell = null, bool hasWall = true, float gapTo = 128f)
        {
            var street = new Street();
            string[] words = cell == null ? Array.Empty<string>() : new[] { "gridsize", cell };
            street.AddNet(
                new Vector3(128f, 0f, 32f), new Vector3(-256f, -352f, -32f), new Vector3(352f, 352f, 32f), words);
            if (hasWall)
            {
                BuildWall(street, gapTo);
            }

            return street;
        }

        // Without a gap when it ends where the net does.
        private static void BuildWall(Street street, float gapTo = 128f)
        {
            street.Build(new Vector3(160f, -500f, -10f), new Vector3(176f, gapTo > 400f ? 500f : 96f, 200f));
            street.Build(new Vector3(160f, gapTo, -10f), new Vector3(176f, 501f, 200f));
        }

        private static List<Vector3> Watch(Street street, Entity who, int atMost)
        {
            var places = new List<Vector3>();
            street.Until(() =>
            {
                places.Add(who.Place);
                return who.Walk.Errand == null;
            }, atMost);
            return places;
        }

        private static Errand To(Vector3 place, float yaw) =>
            new Errand { Place = place, Reach = 32f, IsExact = true, Yaw = yaw };
    }
}

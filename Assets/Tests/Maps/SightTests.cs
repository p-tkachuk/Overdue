using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// What can be seen from where, in a row of rooms along X, each 100 units wide, with a face each. Room 0 goes from 0 to
    /// 100 and is cluster 0 and area 1. What lies left of it is a wall.
    /// </summary>
    public sealed class SightTests
    {
        private static readonly HashSet<int> SHUT = new HashSet<int>();

        [Test]
        public void TheFacesOfWhatTheEyesClusterSeesAreSeen()
        {
            ISight sight = ReadRooms(out IMap map, (0, new[] { 0, 2 }), (1, new[] { 1 }), (2, new[] { 0, 2 }));

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 2 }));
            sight.LookFrom(InRoom(1), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void ManyClustersThatAreNotSeenAreSkipped()
        {
            var sees = Enumerable.Range(0, 80).Select(room => (room, new[] { room })).ToArray();
            sees[3] = (3, new[] { 0, 3, 77 });
            ISight sight = ReadRooms(out IMap map, sees);

            sight.LookFrom(InRoom(3), SHUT);

            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 3, 77 }));
        }

        // Room 2 sees room 0, and room 0 does not see it: such a map has a hole there.
        [TestCase(false, new[] { 0, 1 })]
        [TestCase(true, new[] { 0, 1, 2 })]
        public void OnlyWithSightMendedOneSeesWhatSeesOneself(bool isMended, int[] seen)
        {
            var space = new MadeUpSpace(Rooms(4, _ => 1))
            {
                Sees = { [0] = new[] { 0, 1 }, [1] = new[] { 0, 1 }, [2] = new[] { 0, 2 } },
            };
            IMap map = Read(space, 4, isMended);
            ISight sight = map.Sight();

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(seen));
            Assert.That(sight.CanSee(new Vector3(210, 0, 0), new Vector3(290, 50, 50)), Is.EqualTo(isMended), "a box");
            Assert.That(sight.CanSee(new Vector3(310, 0, 0), new Vector3(390, 50, 50)), Is.False, "nobody sees room 3");

            sight.LookFrom(InRoom(2), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 2 }), "the other way it is as it was");
        }

        [Test]
        public void MendedSightDoesNotGoThroughAShutPassage()
        {
            var space = new MadeUpSpace(Rooms(2, room => room + 1))
            {
                Sees = { [1] = new[] { 0, 1 } }, Passages = { (1, 2, 7) },
            };
            IMap map = Read(space, 2, isMended: true);
            ISight sight = map.Sight();

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0 }));
            sight.LookFrom(InRoom(0), new HashSet<int> { 7 });
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void ThroughPassagesThatAreOpenOneSeesOtherAreas()
        {
            // Everything sees everything, but rooms 0, 1 and 2 are areas of their own, one behind the other.
            int[] all = { 0, 1, 2 };
            var space = new MadeUpSpace(Rooms(3, room => room + 1))
            {
                Sees = { [0] = all, [1] = all, [2] = all },
                Passages = { (1, 2, 7), (2, 3, 5) },
            };
            IMap map = Read(space, 3);
            ISight sight = map.Sight();

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0 }));
            sight.LookFrom(InRoom(0), new HashSet<int> { 5 });
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0 }));
            sight.LookFrom(InRoom(0), new HashSet<int> { 7 });
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 1 }));
            sight.LookFrom(InRoom(0), new HashSet<int> { 5, 7, 99 });
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 1, 2 }));
            sight.LookFrom(InRoom(2), new HashSet<int> { 5 });
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 1, 2 }));
            sight.LookFrom(InRoom(0), null);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 1, 2 }), "all are open");
        }

        [Test]
        public void FromAPlaceInNoAreaAllAreasAreSeen()
        {
            int[] all = { 0, 1, 2 };
            var space = new MadeUpSpace(Rooms(3, room => room)) { Sees = { [0] = all, [1] = all } };
            IMap map = Read(space, 3);
            ISight sight = map.Sight();

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(all));
            sight.LookFrom(InRoom(1), SHUT);
            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void FromWithinAWallEverythingIsSeen()
        {
            ISight sight = ReadRooms(out IMap map, (0, new[] { 0 }), (1, new[] { 1 }));

            sight.LookFrom(new Vector3(-50, 0, 0), SHUT);

            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(sight.CanSee(new Vector3(140), new Vector3(150)), Is.True);
        }

        [Test]
        public void AMapThatDoesNotSayWhatIsSeenShowsEverything()
        {
            var made = new MadeUpMap();
            made.AddFace(made.AddFinish("plain"), MadeUpMap.Floor(0, 0, 64, 64));
            IMap map = new MadeUpLevel().Read(made);
            ISight sight = map.Sight();

            sight.LookFrom(new Vector3(8, 8, 8), SHUT);

            Assert.That(sight.CanSee(map.Faces[0]), Is.True);
            Assert.That(sight.CanSee(new Vector3(8), new Vector3(16)), Is.True);
        }

        // Air above 0 with face 0, water below with face 1, and rock below -100. Neither sees the other.
        [TestCase(20f, 0, new[] { 0 })]
        [TestCase(15f, 0, new[] { 0, 1 })]
        [TestCase(-15f, 0, new[] { 0, 1 })]
        [TestCase(-20f, 0, new[] { 1 })]
        [TestCase(-90f, 0, new[] { 1 })]
        [TestCase(-15f, 1, new[] { 1 })]
        public void CloseToTheSurfaceOfWaterOneSeesBothSides(float height, int contentsAbove, int[] seen)
        {
            var air = new MadeUpSpace.Leaf(0, 1, 0) { Contents = contentsAbove };
            var water = new MadeUpSpace.Leaf(1, 1, 1) { Contents = 32 };
            IMap map = Read(
                new MadeUpSpace(new MadeUpSpace.Cut(Vector3.UnitZ, 0, air,
                    new MadeUpSpace.Cut(Vector3.UnitZ, -100, water, new MadeUpSpace.Leaf(-1, 0) { Contents = 1 }))), 2);
            ISight sight = map.Sight();

            sight.LookFrom(new Vector3(0, 0, height), SHUT);

            Assert.That(SeenFaces(sight, map), Is.EqualTo(seen));
        }

        [Test]
        public void ABoxIsSeenWhenItTouchesWhatIsInSight()
        {
            ISight sight = ReadRooms(out _, (0, new[] { 0, 2 }), (1, new[] { 1 }), (2, new[] { 2 }), (3, new[] { 3 }));

            sight.LookFrom(InRoom(0), SHUT);

            Assert.That(sight.CanSee(new Vector3(110, 0, 0), new Vector3(190, 50, 50)), Is.False);
            Assert.That(sight.CanSee(new Vector3(110, 0, 0), new Vector3(210, 50, 50)), Is.True);
            Assert.That(sight.CanSee(new Vector3(250, 0, 0), new Vector3(390, 50, 50)), Is.True);
            Assert.That(sight.CanSee(new Vector3(310, 0, 0), new Vector3(390, 50, 50)), Is.False);
            Assert.That(sight.CanSee(new Vector3(-90, 0, 0), new Vector3(-10, 50, 50)), Is.False, "inside the wall");
        }

        // From room 1 to another one, in a row of which the eye in room 0 sees only itself and room 20.
        [TestCase(20, true)]
        [TestCase(19, false)]
        public void ALargeBoxIsLookedAtAsCloselyAsASmallOne(int last, bool isSeen)
        {
            var sees = Enumerable.Range(0, 24).Select(room => (room, new[] { room })).ToArray();
            sees[0] = (0, new[] { 0, 20 });
            ISight sight = ReadRooms(out _, sees);

            sight.LookFrom(InRoom(0), SHUT);

            Assert.That(sight.CanSee(new Vector3(110, 0, 0), new Vector3(last * 100 + 90, 50, 50)), Is.EqualTo(isSeen));
        }

        [Test]
        public void ABoxInManyAreasIsSeenThroughAnyOfThem()
        {
            // Each room is an area of its own, and only that of room 2 is joined to that of room 0.
            int[] all = { 0, 1, 2, 3, 4 };
            var space = new MadeUpSpace(Rooms(5, room => room + 1)) { Sees = { [0] = all }, Passages = { (1, 3, 7) } };
            ISight sight = Read(space, 5).Sight();
            Vector3 lowest = new Vector3(110, 0, 0), highest = new Vector3(490, 50, 50);

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(sight.CanSee(lowest, highest), Is.False);
            sight.LookFrom(InRoom(0), new HashSet<int> { 7 });
            Assert.That(sight.CanSee(lowest, highest), Is.True);
        }

        [Test]
        public void AMapWithDamagedSightIsRefused()
        {
            // Three clusters: their number, two offsets for each, and then the rows of one byte.
            const int FIRST_ROW = 28;
            AssertRefused(table => BitConverter.GetBytes(FIRST_ROW + 3).CopyTo(table, 4), "a row behind the table");
            AssertRefused(table => BitConverter.GetBytes(-1).CopyTo(table, 12), "a row before the table");
            AssertRefused(table => BitConverter.GetBytes(int.MaxValue).CopyTo(table, 0), "more clusters than fit");
            AssertRefused(table => table[FIRST_ROW + 2] = 0, "a row that is broken off");
            AssertRefused(table => table[FIRST_ROW] = table[FIRST_ROW + 1] = 0, "a 0 that stands for nothing");

            Assert.Throws<InvalidDataException>(
                () => Read(new MadeUpSpace(Rooms(3, _ => 1)) { Rows = 2 }, 3), "a leaf's cluster without a row");

            void AssertRefused(Action<byte[]> spoil, string why) => Assert.Throws<InvalidDataException>(
                () => Read(new MadeUpSpace(Rooms(3, _ => 1)) { Spoil = spoil }, 3), why);
        }

        [Test]
        public void ABoxBehindAShutPassageIsNotSeen()
        {
            int[] all = { 0, 1 };
            var space = new MadeUpSpace(Rooms(2, room => room + 1))
            {
                Sees = { [0] = all, [1] = all }, Passages = { (1, 2, 0) },
            };
            ISight sight = Read(space, 2).Sight();

            sight.LookFrom(InRoom(0), SHUT);
            Assert.That(sight.CanSee(new Vector3(110, 0, 0), new Vector3(190, 50, 50)), Is.False);
            Assert.That(sight.CanSee(new Vector3(90, 0, 0), new Vector3(190, 50, 50)), Is.True, "in the passage");
            sight.LookFrom(InRoom(0), new HashSet<int> { 0 });
            Assert.That(sight.CanSee(new Vector3(110, 0, 0), new Vector3(190, 50, 50)), Is.True);
        }

        [TestCase(93f, true)]
        [TestCase(91f, false)]
        public void ForBoxesTheSightIsAsWideAsFrom8UnitsAround(float x, bool isSeen)
        {
            ISight sight = ReadRooms(out IMap map, (0, new[] { 0 }), (1, new[] { 1, 2 }), (2, new[] { 2 }));

            sight.LookFrom(new Vector3(x, 0, 0), SHUT);

            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0 }));
            Assert.That(sight.CanSee(new Vector3(210, 0, 0), new Vector3(290, 50, 50)), Is.EqualTo(isSeen));
        }

        [Test]
        public void ItSaysWhenOtherFacesCanBeSeen()
        {
            int[] all = { 0, 1 };
            var space = new MadeUpSpace(Rooms(2, room => room + 1))
            {
                Sees = { [0] = all, [1] = all }, Passages = { (1, 2, 0) },
            };
            ISight sight = Read(space, 2).Sight();
            var open = new HashSet<int>();

            Assert.That(sight.LookFrom(InRoom(0), open), Is.True, "at first");
            Assert.That(sight.LookFrom(InRoom(0), open), Is.False);
            Assert.That(sight.LookFrom(InRoom(0) + new Vector3(5, 0, 0), open), Is.False);
            open.Add(0);
            Assert.That(sight.LookFrom(InRoom(0), open), Is.True, "a passage was opened");
            open.Clear();
            Assert.That(sight.LookFrom(InRoom(0), open), Is.True, "a passage was shut");
            Assert.That(sight.LookFrom(InRoom(1), open), Is.True, "another room");
        }

        [Test]
        public void FacesOfOtherBodiesAreLeftToTheirBoxes()
        {
            var made = new MadeUpMap { Space = new MadeUpSpace(Rooms(2, _ => 1)) };
            int plain = made.AddFinish("plain");
            made.AddFace(plain, MadeUpMap.Floor(0, 0, 64, 64));
            made.AddFace(plain, MadeUpMap.Floor(100, 0, 164, 64));
            made.AddFace(plain, MadeUpMap.Floor(100, 0, 164, 64, 8), body: 1);
            IMap map = new MadeUpLevel().Read(made);
            ISight sight = map.Sight();

            sight.LookFrom(InRoom(0), SHUT);

            Assert.That(SeenFaces(sight, map), Is.EqualTo(new[] { 0, 2 }));
        }

        [Test]
        public void LookingAroundInKnownPlacesMakesNoGarbage()
        {
            ISight sight = ReadRooms(out IMap map, (0, new[] { 0, 1 }), (1, new[] { 0, 1 }), (2, new[] { 2 }));
            Turn();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 100; round++)
            {
                Turn();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(20000));

            void Turn()
            {
                for (int x = 5; x < 295; x += 10)
                {
                    sight.LookFrom(new Vector3(x, 0, 0), SHUT);
                    sight.CanSee(map.Faces[1]);
                    sight.CanSee(new Vector3(110, 0, 0), new Vector3(190, 50, 50));
                }
            }
        }

        // ---- Helpers

        private static Vector3 InRoom(int room) => new Vector3(room * 100 + 50, 0, 0);

        // Rooms in a row, each with the face of its number.
        private static MadeUpSpace.Part Rooms(int count, Func<int, int> areaOf)
        {
            MadeUpSpace.Part rest = new MadeUpSpace.Leaf(count - 1, areaOf(count - 1), count - 1);
            for (int room = count - 2; room >= 0; room--)
            {
                rest = new MadeUpSpace.Cut(
                    Vector3.UnitX, (room + 1) * 100, rest, new MadeUpSpace.Leaf(room, areaOf(room), room));
            }

            return new MadeUpSpace.Cut(Vector3.UnitX, 0, rest, new MadeUpSpace.Leaf(-1, 0) { Contents = 1 });
        }

        // All rooms are in one area.
        private static ISight ReadRooms(out IMap map, params (int Room, int[] Sees)[] rooms)
        {
            var space = new MadeUpSpace(Rooms(rooms.Length, _ => 1));
            foreach ((int room, int[] sees) in rooms)
            {
                space.Sees[room] = sees;
            }

            map = Read(space, rooms.Length);
            return map.Sight();
        }

        private static IMap Read(MadeUpSpace space, int faces, bool isMended = false)
        {
            var made = new MadeUpMap { Space = space };
            int plain = made.AddFinish("plain");
            for (int face = 0; face < faces; face++)
            {
                made.AddFace(plain, MadeUpMap.Floor(face * 100, 0, face * 100 + 64, 64));
            }

            return new MadeUpLevel { Choices = { MendsSight = isMended } }.Read(made);
        }

        private static int[] SeenFaces(ISight sight, IMap map) =>
            map.Faces.Where(sight.CanSee).Select(face => face.Number).ToArray();
    }
}

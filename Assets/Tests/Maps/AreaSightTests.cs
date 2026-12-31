using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// What is in sight from near a place, in rooms of one area that lie in a row along X, each 100 long, with a wall
    /// before the first one. Each room sees itself and what the test says.
    /// </summary>
    public sealed class AreaSightTests
    {
        private const int WALL = 1;
        private const float LENGTH = 100f;

        private static readonly ISet<int> SHUT = new HashSet<int>();

        [Test]
        public void WhatTheMapDoesNotLetSeeIsOutOfSight()
        {
            IAreas areas = Read(3, (0, new[] { 0, 1 }));

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 0, 1 }));
            areas.GoTo(InRoom(1), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 1 }), "the other way the map does not say it");
            Assert.That(Joined(areas, 3), Is.EqualTo(new[] { 0, 1, 2 }), "all the same they are joined");
        }

        [Test]
        public void OneSeesFromAllThatIsNear()
        {
            IAreas areas = Read(3, (1, new[] { 1, 2 }));

            areas.GoTo(new Vector3(91, 0, 0), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 0 }));
            areas.GoTo(new Vector3(93, 0, 0), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void ItSaysWhenSomethingElseIsInSight()
        {
            IAreas areas = Read(3, (1, new[] { 1, 2 }));

            Assert.That(areas.GoTo(InRoom(0), SHUT), Is.True, "at first");
            Assert.That(areas.GoTo(InRoom(0) + new Vector3(5, 0, 0), SHUT), Is.False);
            Assert.That(areas.GoTo(new Vector3(95, 0, 0), SHUT), Is.True, "another room is near");
            Assert.That(areas.GoTo(new Vector3(96, 0, 0), SHUT), Is.False);
            Assert.That(areas.GoTo(InRoom(0), SHUT), Is.True);
        }

        [Test]
        public void WhatIsWithinAWallIsNotInSightAndFromDeepWithinNothingIs()
        {
            IAreas areas = Read(2);

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(areas.IsInSight(new Vector3(-60, 0, 0), new Vector3(-50, 10, 10)), Is.False);
            Assert.That(areas.IsInSight(new Vector3(-60, 0, 0), new Vector3(10, 10, 10)), Is.True, "it stands out");

            areas.GoTo(new Vector3(-50, 0, 0), SHUT);
            Assert.That(Seen(areas, 2), Is.Empty);
            Assert.That(Joined(areas, 2), Is.EqualTo(new[] { 0, 1 }), "but everything is joined");
            areas.GoTo(new Vector3(-5, 0, 0), SHUT);
            Assert.That(Seen(areas, 2), Is.EqualTo(new[] { 0 }), "a room is near");
        }

        [Test]
        public void InAMapThatDoesNotSayItEverythingIsInSightButWhatIsWithinWalls()
        {
            IAreas areas = Read(3, rows: 0);

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(areas.IsInSight(new Vector3(-60, 0, 0), new Vector3(-50, 10, 10)), Is.False);

            Assert.That(areas.GoTo(new Vector3(-50, 0, 0), SHUT), Is.True);
            Assert.That(Seen(areas, 3), Is.Empty, "from deep within walls");
            Assert.That(areas.GoTo(InRoom(1), SHUT), Is.True);
            Assert.That(areas.GoTo(InRoom(2), SHUT), Is.False);
        }

        // What is heard is as in the game, also when the player has what is drawn mended.
        [Test]
        public void ItGoesByTheMapItselfWhereWhatIsDrawnIsMended()
        {
            IAreas areas = Read(3, null, isMended: true, (0, new[] { 0, 1 }));

            areas.GoTo(InRoom(1), SHUT);
            Assert.That(Seen(areas, 3), Is.EqualTo(new[] { 1 }));
        }

        // As the game has it: what ends at a cut is behind it, and what begins there is in front of it.
        [Test]
        public void WhatOnlyTouchesACutIsOnOneSideOfIt()
        {
            IAreas areas = Read(3);

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(areas.IsInSight(new Vector3(90, 0, 0), new Vector3(100, 10, 10)), Is.True);
            Assert.That(areas.IsInSight(new Vector3(100, 0, 0), new Vector3(110, 10, 10)), Is.False);
            Assert.That(areas.IsInSight(new Vector3(99, 0, 0), new Vector3(110, 10, 10)), Is.True);
        }

        // Rooms 1 to 16 are 16 clusters. With one more it is wide, and goes by all below the cut that first divides it,
        // which is that between rooms 1 and 2.
        [TestCase(19, 110, 1690, false)]
        [TestCase(19, 110, 1790, true)]
        [TestCase(0, 110, 1790, false)]
        [TestCase(1, 210, 1890, false)]
        public void WhatIsVeryWideIsInSightWithAllBelowTheCutThatDividesIt(int room, int from, int to, bool isSeen)
        {
            IAreas areas = Read(20);

            areas.GoTo(InRoom(room), SHUT);
            Assert.That(areas.IsInSight(new Vector3(from, 0, 0), new Vector3(to, 10, 10)), Is.EqualTo(isSeen));
        }

        [Test]
        public void ItMakesNoGarbage()
        {
            IAreas areas = Read(20, (0, new[] { 0, 1 }));
            Ask();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 100; round++)
            {
                Ask();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);

            void Ask()
            {
                for (int room = 0; room < 3; room++)
                {
                    areas.GoTo(InRoom(room), SHUT);
                    areas.IsInSight(new Vector3(110, 0, 0), new Vector3(290, 50, 50));
                    areas.IsInSight(new Vector3(310, 0, 0), new Vector3(1990, 50, 50));
                }
            }
        }

        private static int[] Seen(IAreas areas, int rooms) => Rooms(rooms, areas.IsInSight);

        private static int[] Joined(IAreas areas, int rooms) => Rooms(rooms, areas.AreJoinedTo);

        private static int[] Rooms(int rooms, Func<Vector3, Vector3, bool> has)
        {
            var found = new List<int>();
            for (int room = 0; room < rooms; room++)
            {
                if (has(InRoom(room) - new Vector3(5), InRoom(room) + new Vector3(5)))
                {
                    found.Add(room);
                }
            }

            return found.ToArray();
        }

        private static Vector3 InRoom(int room) => new Vector3(room * LENGTH + LENGTH / 2, 0, 0);

        private static IAreas Read(int rooms, params (int Room, int[] Sees)[] sees) => Read(rooms, null, false, sees);

        private static IAreas Read(int rooms, int? rows) => Read(rooms, rows, false);

        // Room 0 is cluster 0 and so on. Each cut has the rooms behind it in front, and one room at its back.
        private static IAreas Read(int rooms, int? rows, bool isMended, params (int Room, int[] Sees)[] sees)
        {
            MadeUpSpace.Part all = new MadeUpSpace.Leaf(rooms - 1, 1);
            for (int room = rooms - 1; room > 0; room--)
            {
                all = new MadeUpSpace.Cut(Vector3.UnitX, room * LENGTH, all, new MadeUpSpace.Leaf(room - 1, 1));
            }

            all = new MadeUpSpace.Cut(Vector3.UnitX, 0, all, new MadeUpSpace.Leaf(-1, 0) { Contents = WALL });
            var space = new MadeUpSpace(all) { Rows = rows };
            foreach ((int room, int[] seen) in sees)
            {
                space.Sees[room] = seen;
            }

            var level = new MadeUpLevel { Choices = { MendsSight = isMended } };
            return level.Read(new MadeUpMap { Space = space }).Areas();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// Which areas are joined, in rooms that lie in a row along X, each 100 long, with a wall before the first one.
    /// From each room one sees all of them.
    /// </summary>
    public sealed class AreaTests
    {
        private const int WALL = 1;
        private const float LENGTH = 100f;

        private static readonly ISet<int> SHUT = new HashSet<int>();

        [Test]
        public void WhatIsBehindAShutPassageIsNotJoined()
        {
            IAreas areas = Read(3, (1, 2, 7), (2, 3, 5));

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0 }));
            areas.GoTo(InRoom(0), new HashSet<int> { 5 });
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0 }));
            areas.GoTo(InRoom(0), new HashSet<int> { 7 });
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0, 1 }));
            areas.GoTo(InRoom(2), new HashSet<int> { 5 });
            Assert.That(Joined(areas), Is.EqualTo(new[] { 1, 2 }));
            areas.GoTo(InRoom(0), new HashSet<int> { 5, 7 });
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0, 1, 2 }));
            areas.GoTo(InRoom(0), null);
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0, 1, 2 }), "all are open");
        }

        [Test]
        public void ItSaysWhenOtherAreasAreJoined()
        {
            IAreas areas = Read(3, (1, 2, 7), (2, 3, 5));
            var open = new HashSet<int>();

            Assert.That(areas.GoTo(InRoom(0), open), Is.True, "at first");
            Assert.That(areas.GoTo(InRoom(0) + new Vector3(5, 0, 0), open), Is.False);
            open.Add(5);
            Assert.That(areas.GoTo(InRoom(0), open), Is.False, "a passage between two others");
            open.Add(7);
            Assert.That(areas.GoTo(InRoom(0), open), Is.True, "a passage was opened");
            Assert.That(areas.GoTo(InRoom(2), open), Is.False, "another room, joined to the same");
            open.Remove(7);
            Assert.That(areas.GoTo(InRoom(2), open), Is.True, "a passage was shut");
        }

        [Test]
        public void WhatStandsInThePassageIsJoinedToBothSides()
        {
            IAreas areas = Read(2, (1, 2, 7));
            Vector3 lowest = new Vector3(90, 0, 0), highest = new Vector3(110, 50, 50);

            areas.GoTo(InRoom(0), SHUT);
            Assert.That(areas.AreJoinedTo(lowest, highest), Is.True);
            areas.GoTo(InRoom(1), SHUT);
            Assert.That(areas.AreJoinedTo(lowest, highest), Is.True);
        }

        [Test]
        public void WhatIsWithinAWallIsInNoArea()
        {
            IAreas areas = Read(2, (1, 2, 7));

            areas.GoTo(InRoom(0), new HashSet<int> { 7 });
            Assert.That(areas.AreJoinedTo(new Vector3(-60, 0, 0), new Vector3(-50, 10, 10)), Is.False);
            Assert.That(areas.AreJoinedTo(new Vector3(-60, 0, 0), new Vector3(10, 10, 10)), Is.True, "it stands out");
        }

        [Test]
        public void FromWithinAWallEverythingIsJoined()
        {
            IAreas areas = Read(3, (1, 2, 7), (2, 3, 5));

            areas.GoTo(new Vector3(-50, 0, 0), SHUT);
            Assert.That(Joined(areas), Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void ItMakesNoGarbage()
        {
            IAreas areas = Read(3, (1, 2, 7), (2, 3, 5));
            var open = new HashSet<int> { 7 };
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
                    areas.GoTo(InRoom(room), room == 1 ? SHUT : open);
                    areas.AreJoinedTo(new Vector3(110, 0, 0), new Vector3(290, 50, 50));
                }
            }
        }

        private static int[] Joined(IAreas areas) => Enumerable.Range(0, 3).Where(
            room => areas.AreJoinedTo(InRoom(room) - new Vector3(5), InRoom(room) + new Vector3(5))).ToArray();

        private static Vector3 InRoom(int room) => new Vector3(room * LENGTH + LENGTH / 2, 0, 0);

        // Room 0 is area 1 and so on, as area 0 is that of the walls. Behind the last room it goes on.
        private static IAreas Read(int rooms, params (int, int, int)[] passages)
        {
            MadeUpSpace.Part all = new MadeUpSpace.Leaf(rooms - 1, rooms);
            for (int room = rooms - 1; room > 0; room--)
            {
                all = new MadeUpSpace.Cut(Vector3.UnitX, room * LENGTH, all, new MadeUpSpace.Leaf(room - 1, room));
            }

            all = new MadeUpSpace.Cut(Vector3.UnitX, 0, all, new MadeUpSpace.Leaf(-1, 0) { Contents = WALL });
            var space = new MadeUpSpace(all);
            space.Passages.AddRange(passages);
            for (int room = 0; room < rooms; room++)
            {
                space.Sees[room] = Enumerable.Range(0, rooms).ToArray();
            }

            return new MadeUpLevel().Read(new MadeUpMap { Space = space }).Areas();
        }
    }
}

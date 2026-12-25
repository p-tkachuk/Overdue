using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Doors that go together: all of them take the same time for their ways.</summary>
    internal sealed class DoorTeam
    {
        private readonly List<int> numbers = new List<int>();
        private float shortest = float.PositiveInfinity;
        private float speedOfFirst;

        /// <summary>The number of the first one, whose speed counts for all.</summary>
        public int First => numbers[0];

        /// <summary>To be done for one after the other, by their numbers.</summary>
        public void Add(Entity door)
        {
            DrawnWay way = DrawnWay.Of(door, Classes.Of(door));
            if (numbers.Count == 0)
            {
                speedOfFirst = way.Speed;
            }

            numbers.Add(door.Number);
            shortest = Math.Min(shortest, Math.Abs(way.Length));
        }

        /// <summary>The number of the door behind one of them; <see cref="EntityBits.NOBODY"/> for the last.</summary>
        public int After(int number)
        {
            int next = numbers.BinarySearch(number) + 1;
            return next < numbers.Count ? numbers[next] : EntityBits.NOBODY;
        }

        /// <summary>
        /// How fast one of them goes, so that it arrives with that one which has the shortest way. When that goes
        /// nowhere at all, each keeps its own speed.
        /// </summary>
        public float SpeedOf(DrawnWay way) =>
            shortest > 0f ? speedOfFirst * (Math.Abs(way.Length) / shortest) : way.Speed;
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the space of a level: a flat floor, and the boxes of those in the way. Only a box that goes
    /// straight down is asked for here.
    /// </summary>
    internal sealed class FlatGround : ISpace
    {
        // So far above a thing one rests on it.
        private const float GAP = 0.03125f;

        private readonly Level level;

        public FlatGround(Level level) => this.level = level;

        /// <summary>How high the floor is; null for an abyss.</summary>
        public float? Floor { get; set; } = 0f;

        /// <summary>Whether what falls begins in a wall.</summary>
        public bool HasWall { get; set; }

        /// <summary>Whether it never gets out of that. The floor is under it all the same.</summary>
        public bool IsWallThick { get; set; }

        /// <summary>What the last fall was asked to be stopped by.</summary>
        public Obstacles Obstacles { get; private set; }

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            if (from.X != to.X || from.Y != to.Y || to.Z >= from.Z)
            {
                throw new NotSupportedException("Only falls are made here.");
            }

            Obstacles = obstacles;
            float end = Floor is float floor && from.Z + lowest.Z >= floor ? floor + GAP - lowest.Z : float.MinValue;
            Entity on = null, inside = null;
            foreach (Entity one in level.Entities)
            {
                bool isBeside = one.Stops != Stops.Box || one == obstacles.Except
                    || Math.Abs(one.Place.X - from.X) >= one.Highest.X + highest.X
                    || Math.Abs(one.Place.Y - from.Y) >= one.Highest.Y + highest.Y;
                float top = one.Place.Z + one.Highest.Z;
                if (isBeside || (obstacles.OfEntities & Matter.Somebody) == 0)
                {
                    continue;
                }

                if (from.Z + lowest.Z < top && from.Z + highest.Z > one.Place.Z + one.Lowest.Z)
                {
                    inside ??= one;
                }
                else if (from.Z + lowest.Z >= top && top + GAP - lowest.Z > end)
                {
                    end = top + GAP - lowest.Z;
                    on = one;
                }
            }

            bool isStopped = end > to.Z;
            var place = new Vector3(from.X, from.Y, isStopped ? end : to.Z);
            return new Meeting(
                isStopped ? (from.Z - place.Z) / (from.Z - to.Z) : 1f, place, Vector3.UnitZ, 0f, on, Matter.Solid, null,
                HasWall, inside, HasWall && IsWallThick);
        }

        public Matter At(Vector3 point) => throw new NotSupportedException();

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException();
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A space of endless walls, and of the boxes of all in the level who are <see cref="Stops.Box"/>. What a move
    /// begins in does not stop it, and it says in whose box it begins.
    /// </summary>
    internal sealed class AimSpace : ISpace
    {
        /// <summary>So far before what stops it a move ends.</summary>
        public const float OFF = 0.03125f;

        // Who goes along a side is not stopped by it, though numbers are not exact.
        private const float SLACK = 0.0001f;

        private readonly Level level;
        private readonly List<Wall> walls = new List<Wall>();

        public AimSpace(Level level) => this.level = level;

        /// <summary>A wall that fills all behind a side.</summary>
        /// <param name="normal">Which way the side faces.</param>
        /// <param name="distance">Where it lies: dot(normal, place) of all places on it.</param>
        /// <param name="body">Whose body it is; null for the map's. It goes with him.</param>
        public void AddWall(Vector3 normal, float distance, Matter matter = Matter.Solid, Entity body = null) =>
            walls.Add(new Wall { Normal = normal, Distance = distance, Matter = matter, Body = body });

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            var end = new Stop { Share = 1f };
            Entity beginsIn = null;
            foreach (Wall wall in walls)
            {
                Matter stops = wall.Body == null ? obstacles.OfMap : obstacles.OfEntities;
                bool isThere = wall.Body == null || level.Find(wall.Body.Number) == wall.Body;
                if (isThere && (wall.Body == null || wall.Body != obstacles.Except) && (wall.Matter & stops) != 0)
                {
                    MeetWall(wall, from, to, lowest, highest, ref end);
                }
            }

            if ((obstacles.OfEntities & Matter.Somebody) != 0)
            {
                for (int index = 0; index < level.Entities.Count; index++)
                {
                    Entity other = level.Entities[index];
                    if (other.Stops == Stops.Box && other != obstacles.Except
                        && (obstacles.Passes == null || !obstacles.Passes(other)))
                    {
                        MeetBox(other, from, to, lowest, highest, ref end);
                        beginsIn ??= Holds(other, from, lowest, highest) ? other : null;
                    }
                }
            }

            return new Meeting(
                end.Share, from + (to - from) * end.Share, end.Normal, 0f, end.Body, end.Matter, null, false,
                beginsIn, false);
        }

        public Matter At(Vector3 point) => throw new NotSupportedException();

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException();

        private static void MeetWall(
            Wall wall, Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, ref Stop end)
        {
            var nearest = new Vector3(
                wall.Normal.X > 0f ? lowest.X : highest.X, wall.Normal.Y > 0f ? lowest.Y : highest.Y,
                wall.Normal.Z > 0f ? lowest.Z : highest.Z);
            float before = Vector3.Dot(wall.Normal, from + nearest) - wall.Distance;
            float after = Vector3.Dot(wall.Normal, to + nearest) - wall.Distance;
            if (before >= 0f && after < OFF && after < before - SLACK)
            {
                end.Offer(MathF.Max(0f, (before - OFF) / (before - after)), wall.Normal, wall.Body, wall.Matter);
            }
        }

        private static void MeetBox(
            Entity other, Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, ref Stop end)
        {
            Vector3 low = other.Place + other.Lowest - highest;
            Vector3 high = other.Place + other.Highest - lowest;
            float enters = float.NegativeInfinity;
            float leaves = 1f;
            Vector3 normal = Vector3.Zero;
            for (int axis = 0; axis < 3; axis++)
            {
                float way = Part(to, axis) - Part(from, axis);
                float start = Part(from, axis);
                if (way == 0f)
                {
                    if (start <= Part(low, axis) || start >= Part(high, axis))
                    {
                        return;
                    }

                    continue;
                }

                float near = way > 0f ? Part(low, axis) - OFF : Part(high, axis) + OFF;
                float far = way > 0f ? Part(high, axis) : Part(low, axis);
                float enter = (near - start) / way;
                if (enter > enters)
                {
                    enters = enter;
                    normal = Along(axis, -Math.Sign(way));
                }

                leaves = MathF.Min(leaves, (far - start) / way);
            }

            if (enters >= -SLACK && enters < leaves && enters < 1f)
            {
                end.Offer(MathF.Max(0f, enters), normal, other, Matter.Somebody);
            }
        }

        private static bool Holds(Entity other, Vector3 place, Vector3 lowest, Vector3 highest)
        {
            Vector3 low = place + lowest - other.Place - other.Highest;
            Vector3 high = place + highest - other.Place - other.Lowest;
            return low.X < 0f && low.Y < 0f && low.Z < 0f && high.X > 0f && high.Y > 0f && high.Z > 0f;
        }

        private static float Part(Vector3 of, int axis) => axis == 0 ? of.X : axis == 1 ? of.Y : of.Z;

        private static Vector3 Along(int axis, float length) =>
            new Vector3(axis == 0 ? length : 0f, axis == 1 ? length : 0f, axis == 2 ? length : 0f);

        private struct Stop
        {
            public float Share;
            public Vector3 Normal;
            public Entity Body;
            public Matter Matter;

            public void Offer(float share, Vector3 normal, Entity body, Matter matter)
            {
                if (share < Share)
                {
                    Share = share;
                    Normal = normal;
                    Body = body;
                    Matter = matter;
                }
            }
        }

        private struct Wall
        {
            public Vector3 Normal;
            public float Distance;
            public Matter Matter;
            public Entity Body;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// What is in the way in a level of a <see cref="MoverMap"/>, where all is made of blocks. For a body that is
    /// turned the box that moves is turned with it, which is right for boxes that stand on it or are far from it.
    /// </summary>
    internal sealed class MoverSpace : ISpace
    {
        private const float GAP = 1f / 32f;
        private const float TOUCHING = 0.001f;

        // Stops so near to each other are at one place, and the map comes first there.
        private const float SAME = 0.01f;

        private readonly Level level;

        public MoverSpace(Level level) => this.level = level;

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            var way = new Way(from, to, lowest, highest);
            foreach (Solid solid in level.Map.Bodies[0].Solids)
            {
                if ((solid.Matter & obstacles.OfMap) != 0)
                {
                    way.Meet(null, solid, Vector3.Zero, Vector3.Zero);
                }
            }

            foreach (Entity entity in level.Entities)
            {
                if (entity == obstacles.Except || obstacles.Passes != null && obstacles.Passes(entity))
                {
                    continue;
                }

                if (entity.Stops == Stops.Box && (obstacles.OfEntities & Matter.Somebody) != 0)
                {
                    way.MeetBox(entity, entity.Place + entity.Lowest, entity.Place + entity.Highest);
                }
                else if (entity.Stops == Stops.Body && entity.Look.Body > 0)
                {
                    foreach (Solid solid in level.Map.Bodies[entity.Look.Body].Solids)
                    {
                        if ((solid.Matter & obstacles.OfEntities) != 0)
                        {
                            way.Meet(entity, solid, entity.Place, entity.Angles);
                        }
                    }
                }
            }

            return way.End();
        }

        public Matter At(Vector3 point) => throw new NotSupportedException("Nobody asks for a point here.");

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found)
        {
            found.Clear();
            for (int index = 0; index < level.Entities.Count; index++)
            {
                Entity entity = level.Entities[index];
                if (kind != Stops.Nothing && entity.Stops == kind && IsWithin(
                    Vector3.Zero, entity.Place + entity.Lowest - highest, entity.Place + entity.Highest - lowest))
                {
                    found.Add(entity);
                }
            }
        }

        /// <summary>Turns something as a body with these angles is turned.</summary>
        public static Vector3 Turn(Vector3 what, Vector3 angles) =>
            About(About(About(what, Vector3.UnitX, angles.Z), Vector3.UnitY, angles.X), Vector3.UnitZ, angles.Y);

        private static Vector3 TurnBack(Vector3 what, Vector3 angles) =>
            About(About(About(what, Vector3.UnitZ, -angles.Y), Vector3.UnitY, -angles.X), Vector3.UnitX, -angles.Z);

        private static Vector3 About(Vector3 what, Vector3 axis, float degrees) => degrees == 0f
            ? what : Vector3.Transform(what, Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180f));

        // Touching is being in it.
        private static bool IsWithin(Vector3 place, Vector3 near, Vector3 far) =>
            place.X >= near.X - TOUCHING && place.Y >= near.Y - TOUCHING && place.Z >= near.Z - TOUCHING
            && place.X <= far.X + TOUCHING && place.Y <= far.Y + TOUCHING && place.Z <= far.Z + TOUCHING;

        // One move, with the nearest that it has met so far.
        private sealed class Way
        {
            private readonly Vector3 from, to, lowest, highest;
            private float share = 1f;
            private float distance;
            private Vector3 normal;
            private Entity met, beginsIn;
            private Matter matter;
            private bool beginsInMap, stays;

            public Way(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest) =>
                (this.from, this.to, this.lowest, this.highest) = (from, to, lowest, highest);

            public Meeting End() => new Meeting(
                share, Vector3.Lerp(from, to, share), normal, distance, met, matter, null, beginsInMap, beginsIn,
                stays);

            public void MeetBox(Entity whose, Vector3 low, Vector3 high) =>
                Meet(whose, low, high, Matter.Somebody, Vector3.Zero, Vector3.Zero);

            public void Meet(Entity whose, Solid solid, Vector3 place, Vector3 angles)
            {
                (Vector3 low, Vector3 high) = MoverMap.CornersOf(solid);
                Meet(whose, low, high, solid.Matter, place, angles);
            }

            private void Meet(Entity whose, Vector3 low, Vector3 high, Matter made, Vector3 place, Vector3 angles)
            {
                Vector3 begin = TurnBack(from - place, angles);
                Vector3 end = TurnBack(to - place, angles);
                Vector3 near = low - highest;
                Vector3 far = high - lowest;
                if (IsWithin(begin, near, far))
                {
                    beginsInMap |= whose == null;
                    beginsIn ??= whose;
                    stays |= IsWithin(end, near, far);
                    return;
                }

                float at = Enters(begin, end, near, far, out Vector3 side);
                if (at < share - (met == null && share < 1f ? SAME / Vector3.Distance(from, to) : 0f))
                {
                    share = at;
                    met = whose;
                    matter = made;
                    normal = Turn(side, angles);
                    distance = Vector3.Dot(side, side.X + side.Y + side.Z > 0f ? high : low)
                        + Vector3.Dot(normal, place);
                }
            }

            // After how much of the way it is a little before the block; more than 1 if it never gets there.
            private static float Enters(Vector3 begin, Vector3 end, Vector3 near, Vector3 far, out Vector3 side)
            {
                const float NEVER = 2f;
                float first = float.NegativeInfinity;
                float last = 1f;
                side = Vector3.Zero;
                for (int axis = 0; axis < 3; axis++)
                {
                    Vector3 along = axis == 0 ? Vector3.UnitX : axis == 1 ? Vector3.UnitY : Vector3.UnitZ;
                    float start = Vector3.Dot(begin, along);
                    float way = Vector3.Dot(end, along) - start;
                    float low = Vector3.Dot(near, along);
                    float high = Vector3.Dot(far, along);
                    if (Math.Abs(way) < TOUCHING)
                    {
                        if (start < low || start > high)
                        {
                            return NEVER;
                        }

                        continue;
                    }

                    float enters = ((way > 0f ? low : high) - start) / way - GAP / Math.Abs(way);
                    last = Math.Min(last, ((way > 0f ? high : low) - start) / way);
                    if (enters > first)
                    {
                        first = enters;
                        side = way > 0f ? -along : along;
                    }
                }

                return first <= last && last >= 0f && first < 1f ? Math.Max(first, 0f) : NEVER;
            }
        }
    }
}

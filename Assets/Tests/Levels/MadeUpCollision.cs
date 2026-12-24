using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What is in the way in a <see cref="WrittenMap"/>, where all is made of upright blocks.</summary>
    internal sealed class MadeUpCollision : ICollision
    {
        public ISpace Enter(Level level) => new Space(level);

        private sealed class Space : ISpace
        {
            private const float GAP = 1f / 32f;

            private readonly Level level;

            public Space(Level level) => this.level = level;

            public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
            {
                float share = 1f;
                Vector3 normal = Vector3.Zero;
                Vector3 onSide = Vector3.Zero;
                Entity met = null;
                Entity beginsIn = null;
                Matter matter = Matter.None;
                bool beginsInMap = false;
                bool stays = false;
                foreach ((Entity of, Vector3 low, Vector3 high, Matter made) in InTheWay(obstacles))
                {
                    Vector3 near = low - highest;
                    Vector3 far = high - lowest;
                    if (IsWithin(from, near, far))
                    {
                        beginsInMap |= of == null;
                        beginsIn ??= of;
                        stays |= IsWithin(to, near, far);
                    }
                    else if (Enters(from, to, near, far, out Vector3 side) is float at && at < share)
                    {
                        (share, normal, met, matter) = (at, side, of, made);
                        onSide = side.X + side.Y + side.Z > 0f ? high : low;
                    }
                }

                return new Meeting(
                    share, Vector3.Lerp(from, to, share), normal, Vector3.Dot(normal, onSide), met, matter, null,
                    beginsInMap, beginsIn, stays);
            }

            public Matter At(Vector3 point) => throw new NotSupportedException();

            public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found)
            {
                found.Clear();
                foreach (Entity entity in level.Entities.Where(entity => entity.Stops == kind))
                {
                    Vector3 near = entity.Place + entity.Lowest - highest;
                    if (IsWithin(Vector3.Zero, near, entity.Place + entity.Highest - lowest))
                    {
                        found.Add(entity);
                    }
                }
            }

            // Touching is being in it.
            private static bool IsWithin(Vector3 place, Vector3 near, Vector3 far) =>
                Vector3.Min(place, near) == near && Vector3.Max(place, far) == far;

            // After how much of the way it is a little before the block; null if it never gets there.
            private static float? Enters(Vector3 from, Vector3 to, Vector3 near, Vector3 far, out Vector3 side)
            {
                float first = float.NegativeInfinity;
                float last = 1f;
                side = Vector3.Zero;
                foreach (Vector3 axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
                {
                    float begin = Vector3.Dot(from, axis);
                    float way = Vector3.Dot(to, axis) - begin;
                    float low = Vector3.Dot(near, axis);
                    float high = Vector3.Dot(far, axis);
                    if (way == 0f)
                    {
                        if (begin < low || begin > high)
                        {
                            return null;
                        }

                        continue;
                    }

                    float enters = ((way > 0f ? low : high) - begin) / way - GAP / Math.Abs(way);
                    last = Math.Min(last, ((way > 0f ? high : low) - begin) / way);
                    if (enters > first)
                    {
                        first = enters;
                        side = way > 0f ? -axis : axis;
                    }
                }

                return first <= last && last >= 0f ? Math.Max(first, 0f) : (float?)null;
            }

            // The blocks that stop it, and the corners where they are now.
            private IEnumerable<(Entity Of, Vector3 Lowest, Vector3 Highest, Matter Matter)> InTheWay(
                Obstacles obstacles)
            {
                Matter ofMap = obstacles.OfMap;
                foreach (Solid solid in level.Map.Bodies[0].Solids.Where(solid => (solid.Matter & ofMap) != 0))
                {
                    (Vector3 low, Vector3 high) = WrittenMap.CornersOf(solid);
                    yield return (null, low, high, solid.Matter);
                }

                foreach (Entity entity in level.Entities)
                {
                    if (entity == obstacles.Except || obstacles.Passes != null && obstacles.Passes(entity))
                    {
                        continue;
                    }

                    if (entity.Stops == Stops.Box && (obstacles.OfEntities & Matter.Somebody) != 0)
                    {
                        yield return (
                            entity, entity.Place + entity.Lowest, entity.Place + entity.Highest, Matter.Somebody);
                    }

                    if (entity.Stops == Stops.Body)
                    {
                        Assert(entity.Angles == Vector3.Zero, "Blocks stand upright here.");
                        foreach (Solid solid in level.Map.Bodies[entity.Look.Body].Solids
                            .Where(solid => (solid.Matter & obstacles.OfEntities) != 0))
                        {
                            (Vector3 low, Vector3 high) = WrittenMap.CornersOf(solid);
                            yield return (entity, entity.Place + low, entity.Place + high, solid.Matter);
                        }
                    }
                }
            }

            private static void Assert(bool holds, string message)
            {
                if (!holds)
                {
                    throw new NotSupportedException(message);
                }
            }
        }
    }
}

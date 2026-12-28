using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A space of upright blocks, each of the map or the body of an entity, and of the boxes of all who have one. A
    /// line that begins in one of them is not stopped by it.
    /// </summary>
    internal sealed class CameraSpace : ISpace
    {
        private readonly Level level;
        private readonly List<(Vector3 Lowest, Vector3 Highest, Matter Matter, Entity Body)> blocks =
            new List<(Vector3, Vector3, Matter, Entity)>();

        public CameraSpace(Level level) => this.level = level;

        /// <param name="body">Whose body it is; null for the map's.</param>
        public void Add(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid, Entity body = null) =>
            blocks.Add((lowest, highest, matter, body));

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            if (lowest != Vector3.Zero || highest != Vector3.Zero)
            {
                throw new NotSupportedException("It is no line.");
            }

            float share = 1f;
            Entity stops = null;
            foreach ((Vector3 low, Vector3 high, Matter matter, Entity body) in blocks)
            {
                Matter wanted = body == null ? obstacles.OfMap : obstacles.OfEntities;
                if ((matter & wanted) != 0 && (body == null || IsMet(body, Stops.Body, obstacles)))
                {
                    Meet(low, high, body);
                }
            }

            foreach (Entity entity in level.Entities)
            {
                if ((obstacles.OfEntities & Matter.Somebody) != 0 && IsMet(entity, Stops.Box, obstacles))
                {
                    Meet(entity.Place + entity.Lowest, entity.Place + entity.Highest, entity);
                }
            }

            return new Meeting(
                share, Vector3.Lerp(from, to, share), Vector3.Zero, 0f, stops, Matter.None, null, false, null, false);

            void Meet(Vector3 low, Vector3 high, Entity body)
            {
                float met = Enter(from, to - from, low, high);
                if (met < share)
                {
                    share = met;
                    stops = body;
                }
            }
        }

        public Matter At(Vector3 point) => throw new NotSupportedException();

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException();

        private static bool IsMet(Entity entity, Stops kind, in Obstacles obstacles) =>
            entity.Stops == kind && entity != obstacles.Except && obstacles.Passes?.Invoke(entity) != true;

        // At which share of its way a line enters a block; 1 when it does not.
        private static float Enter(Vector3 from, Vector3 way, Vector3 low, Vector3 high)
        {
            float enters = float.NegativeInfinity, leaves = float.PositiveInfinity;
            for (int axis = 0; axis < 3; axis++)
            {
                float start = Part(from, axis), step = Part(way, axis);
                float first = (Part(low, axis) - start) / step, second = (Part(high, axis) - start) / step;
                if (step == 0f)
                {
                    bool isBeside = start < Part(low, axis) || start > Part(high, axis);
                    first = isBeside ? float.PositiveInfinity : float.NegativeInfinity;
                    second = float.PositiveInfinity;
                }

                enters = MathF.Max(enters, MathF.Min(first, second));
                leaves = MathF.Min(leaves, MathF.Max(first, second));
            }

            return enters >= 0f && enters < leaves ? MathF.Min(enters, 1f) : 1f;
        }

        private static float Part(Vector3 of, int axis) => axis == 0 ? of.X : axis == 1 ? of.Y : of.Z;
    }
}

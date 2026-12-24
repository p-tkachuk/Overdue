using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>
    /// The space of a level. The map's bodies are made ready once, as they never change. The entities are gone through
    /// at each question, as each of them may have changed since the last one.
    /// </summary>
    internal sealed class Space : ISpace
    {
        // A box has as many sides as are added to a turned solid: two along each axis.
        private const int SIDES_OF_BOX = Approach.MOST_ADDED;

        private static readonly Obstacles EVERYTHING = new Obstacles((Matter)~0, (Matter)~0);

        private readonly IReadOnlyList<Entity> entities;
        private readonly BodyShape[] bodies;
        private readonly SolidMeeter solids;

        public Space(Level level)
        {
            entities = level.Entities;
            IReadOnlyList<Body> ofMap = level.Map.Bodies;
            bodies = new BodyShape[ofMap.Count];
            int mostSides = 0;
            for (int index = 0; index < bodies.Length; index++)
            {
                // The first is the map itself, which always stands as it is.
                bodies[index] = new BodyShape(ofMap[index].Solids, index > 0);
                mostSides = Math.Max(mostSides, bodies[index].MostSides);
            }

            solids = new SolidMeeter(mostSides + SIDES_OF_BOX);
        }

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            Vector3d start = from;
            var path = new Path(start, to - start, lowest, highest);
            return Meet(path, obstacles).ToMeeting(path, to);
        }

        public Matter At(Vector3 point) =>
            Meet(new Path(point, default, default, default), EVERYTHING).MatterAtStart;

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found)
        {
            found.Clear();
            if (kind == Stops.Nothing)
            {
                return;
            }

            for (int index = 0; index < entities.Count; index++)
            {
                Entity entity = entities[index];
                if (entity.Stops == kind && IsTouched(entity, lowest, highest))
                {
                    found.Add(entity);
                }
            }
        }

        private static bool IsTouched(Entity entity, in Vector3d lowest, in Vector3d highest)
        {
            Vector3d place = entity.Place;
            Vector3d low = place + entity.Lowest;
            Vector3d high = place + entity.Highest;
            return low.X <= highest.X && high.X >= lowest.X
                && low.Y <= highest.Y && high.Y >= lowest.Y
                && low.Z <= highest.Z && high.Z >= lowest.Z;
        }

        // The highest number comes first and the map last, as the outcome wants it.
        private Outcome Meet(in Path path, in Obstacles obstacles)
        {
            var outcome = new Outcome(path);
            for (int index = entities.Count - 1; index >= 0; index--)
            {
                Entity entity = entities[index];
                switch (entity.Stops)
                {
                    case Stops.Box:
                        MeetBox(entity, path, obstacles, ref outcome);
                        break;
                    case Stops.Body:
                        MeetBody(entity, path, obstacles, ref outcome);
                        break;
                }
            }

            if (bodies.Length > 0)
            {
                solids.Meet(bodies[0], new Stand(Vector3.Zero, Vector3.Zero), path, obstacles.OfMap, null, ref outcome);
            }

            return outcome;
        }

        private void MeetBox(Entity entity, in Path path, in Obstacles obstacles, ref Outcome outcome)
        {
            var box = new Bounds(entity.Lowest, entity.Highest);
            if ((obstacles.OfEntities & Matter.Somebody) != 0
                && path.ComesNear(entity.Place, box, outcome.Until) && IsInTheWay(entity, obstacles))
            {
                solids.MeetBox(box, entity, path, ref outcome);
            }
        }

        private void MeetBody(Entity entity, in Path path, in Obstacles obstacles, ref Outcome outcome)
        {
            int index = entity.Look.Body;
            if (index <= 0 || index >= bodies.Length)
            {
                return;
            }

            BodyShape body = bodies[index];
            Vector3 angles = entity.Angles;
            Bounds bounds = angles == Vector3.Zero ? body.Bounds : body.BoundsAsTurned;
            if (path.ComesNear(entity.Place, bounds, outcome.Until) && IsInTheWay(entity, obstacles))
            {
                solids.Meet(body, new Stand(entity.Place, angles), path, obstacles.OfEntities, entity, ref outcome);
            }
        }

        private static bool IsInTheWay(Entity entity, in Obstacles obstacles) =>
            entity != obstacles.Except && (obstacles.Passes == null || !obstacles.Passes(entity));
    }
}

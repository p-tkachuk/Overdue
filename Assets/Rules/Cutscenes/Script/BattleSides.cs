using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// The cylinders round a source and a target that the places of a battle's script are relative to.
    /// </summary>
    internal sealed class BattleSides
    {
        private const int SOURCE = 1;
        private const int TARGET = 2;
        private const int GAP = 3;
        private const int RING = 4;
        private const int SMALL_SOURCE = 5;
        private const int SMALL_TARGET = 6;
        private const int LOW_GAP = 7;
        private const int COUNT = 8;

        private const float SMALL_RADIUS = 10f;
        private const float SMALL_HEIGHT = 20f;

        /// <summary>Below it a body's box says nothing, and the usual radius is taken.</summary>
        private const float LEAST_RADIUS = 1f;
        private const float USUAL_RADIUS = 20f;

        /// <summary>How far a body that is its own target stands from itself, besides the radii.</summary>
        private const float GAP_TO_ITSELF = 10f;

        /// <summary>By side. A side that is not there has no size and stands at (0, 0, 0).</summary>
        private readonly Cylinder[] cylinders = new Cylinder[COUNT];

        /// <param name="isSame">Whether both are the same body, which then has its target ahead of it.</param>
        public BattleSides(Body source, Body target, bool isSame)
        {
            Vector3 apart = isSame ? AheadOf(source, target) : target.Place - source.Place;
            if (apart.X == 0f && apart.Y == 0f)
            {
                return;
            }

            Vector3 targetPlace = source.Place + apart;
            float sourceRadius = UsedRadius(source);
            float targetRadius = UsedRadius(target);
            float sourceHeight = HeightOf(source);
            float targetHeight = HeightOf(target);

            double toTarget = Math.Atan2(apart.Y, apart.X);
            double targetFacing = toTarget + Math.PI;
            cylinders[SOURCE] = new Cylinder(source.Place, sourceRadius, sourceHeight, toTarget);
            cylinders[TARGET] = new Cylinder(targetPlace, targetRadius, targetHeight, targetFacing);
            cylinders[SMALL_SOURCE] = new Cylinder(source.Place, SMALL_RADIUS, SMALL_HEIGHT, toTarget);
            cylinders[SMALL_TARGET] = new Cylinder(targetPlace, SMALL_RADIUS, SMALL_HEIGHT, targetFacing);

            float foot = Math.Min(source.Place.Z, targetPlace.Z);
            float top = Math.Max(source.Place.Z + sourceHeight, targetPlace.Z + targetHeight);
            var direction = new Vector2(apart.X, apart.Y);
            float distance = direction.Length();
            direction /= distance;

            // Both reach along the line through the bodies: the gap from the near side of one to that of the other, and
            // the ring from far side to far side.
            Cylinder Spanning(float from, float to, float height)
            {
                Vector2 middle = direction * ((from + to) / 2f);
                return new Cylinder(
                    new Vector3(source.Place.X + middle.X, source.Place.Y + middle.Y, foot), (to - from) / 2f, height,
                    toTarget);
            }

            cylinders[GAP] = Spanning(sourceRadius, distance - targetRadius, top - foot);
            cylinders[RING] = Spanning(-sourceRadius, distance + targetRadius, top - foot);
            cylinders[LOW_GAP] = Spanning(sourceRadius, distance - targetRadius, SMALL_HEIGHT);
        }

        public Cylinder Of(int side) => side >= 0 && side < COUNT ? cylinders[side] : default;

        private static Vector3 AheadOf(Body source, Body target)
        {
            float distance = UsedRadius(source) + UsedRadius(target) + GAP_TO_ITSELF;
            return Directions.DirectionOf(new Vector3(0f, source.Yaw, 0f)) * distance;
        }

        /// <summary>Half the diagonal of the body's box seen from above.</summary>
        private static float RadiusOf(Body body) =>
            new Vector2(body.Highest.X - body.Lowest.X, body.Highest.Y - body.Lowest.Y).Length() / 2f;

        private static float UsedRadius(Body body)
        {
            float radius = RadiusOf(body);
            return radius < LEAST_RADIUS ? USUAL_RADIUS : radius;
        }

        private static float HeightOf(Body body) => body.Highest.Z - body.Lowest.Z;
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>
    /// A level's space with one floor, that goes on for ever: the map's own, or the top of an entity's box.
    /// </summary>
    internal sealed class MadeUpFloor : ISpace
    {
        private const float GAP = 1f / 32f;

        /// <summary>How high the floor is; far below everybody for none.</summary>
        public float Height { get; set; }

        /// <summary>The way the floor faces.</summary>
        public Vector3 Normal { get; set; } = Vector3.UnitZ;

        /// <summary>The entity whose top the floor is; null for the map's.</summary>
        public Entity Carrier { get; set; }

        /// <summary>One who has everybody in him; null for none.</summary>
        public Entity Bench { get; set; }

        /// <summary>How often it was asked, and for whom at last.</summary>
        public int Asked { get; private set; }

        public Entity AskedFor { get; private set; }

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            Asked++;
            AskedFor = obstacles.Except;
            if (from.X != to.X || from.Y != to.Y || from.Z <= to.Z)
            {
                throw new ArgumentException("Only a way straight down is known here.");
            }

            const Matter HOLDS = Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;
            if (obstacles.OfMap != HOLDS || obstacles.OfEntities != (HOLDS | Matter.Somebody))
            {
                throw new ArgumentException("Something else is to hold him.");
            }

            if (obstacles.Except == null || obstacles.Except == Bench)
            {
                throw new ArgumentException("He himself is in his way.");
            }

            Matter held = Carrier != null && Carrier.Stops == Stops.Box ? Matter.Somebody : Matter.Solid;
            float top = (Carrier != null ? Carrier.Place.Z + Carrier.Highest.Z : Height) - lowest.Z;
            bool isIn = from.Z < top;
            bool isStopped = !isIn && to.Z < top + GAP;
            float share = isStopped ? Math.Max((from.Z - top - GAP) / (from.Z - to.Z), 0f) : 1f;
            return new Meeting(
                share, Vector3.Lerp(from, to, share), isStopped ? Normal : Vector3.Zero, isStopped ? top : 0f,
                isStopped ? Carrier : null, isStopped ? held : Matter.None, null, isIn && Carrier == null,
                Bench ?? (isIn ? Carrier : null), isIn);
        }

        public Matter At(Vector3 point) => throw new NotSupportedException("Nobody asks for a point.");

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException("Nobody asks who is touched.");
    }
}

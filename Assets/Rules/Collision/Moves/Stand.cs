using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>Where a body stands in the level, and how it is turned there.</summary>
    internal readonly struct Stand
    {
        private readonly Turn turn;

        /// <param name="place">Where the zero of its own coordinates comes to stand.</param>
        /// <param name="angles">Pitch, yaw and roll in degrees.</param>
        public Stand(Vector3 place, Vector3 angles)
        {
            Place = place;
            IsTurned = angles != Vector3.Zero;
            turn = IsTurned ? new Turn(angles) : default;
        }

        public Vector3d Place { get; }

        public bool IsTurned { get; }

        /// <summary>From the body's own directions to those of the level.</summary>
        public Vector3d Apply(in Vector3d own) => IsTurned ? turn.Apply(own) : own;

        /// <summary>From the directions of the level to the body's own.</summary>
        public Vector3d Undo(in Vector3d inLevel) => IsTurned ? turn.Undo(inLevel) : inLevel;
    }
}

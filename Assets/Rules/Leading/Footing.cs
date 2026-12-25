using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Leading
{
    /// <summary>What is under his feet; nothing by default.</summary>
    internal readonly struct Footing
    {
        /// <summary>How much a surface has to face up for him to stand on it: up to about 45 degrees.</summary>
        private const float STEEPEST = 0.7f;

        public Footing(in Meeting meeting)
        {
            Normal = meeting.Normal;
            Entity = meeting.Entity;
        }

        /// <summary>The way the surface faces.</summary>
        public Vector3 Normal { get; }

        /// <summary>Whose surface it is; null for the map's.</summary>
        public Entity Entity { get; }

        /// <summary>Whether he can stand on it.</summary>
        public bool Holds => IsFlat(Normal);

        public static bool IsFlat(Vector3 normal) => normal.Z >= STEEPEST;

        /// <summary>How far the surface rises along a level way.</summary>
        public float RiseAlong(Vector3 way) => -(Normal.X * way.X + Normal.Y * way.Y) / Normal.Z;
    }
}

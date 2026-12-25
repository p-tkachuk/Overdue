using System.Numerics;

namespace Overdue.Leading
{
    /// <summary>Which way he pushes and how fast he wants to go.</summary>
    internal readonly struct Push
    {
        /// <param name="way">Level and of length 1.</param>
        /// <param name="speed">In units a second.</param>
        public Push(Vector3 way, float speed)
        {
            Way = way;
            Speed = speed;
        }

        public Vector3 Way { get; }

        public float Speed { get; }

        /// <summary>Whether he does not push at all, as when no key is held or he is not allowed any speed.</summary>
        public bool IsNone => !(Speed > 0f);
    }
}

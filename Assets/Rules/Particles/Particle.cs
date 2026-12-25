using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>One particle of a generator: how it began. Where it is and how it looks follows from that.</summary>
    internal struct Particle
    {
        /// <summary>Where it began: in the map, or around the emitter when it goes along with that.</summary>
        public Vector3 Start;

        /// <summary>With which it began, in units a second.</summary>
        public Vector3 Velocity;

        /// <summary>When it began, by the milliseconds of its <see cref="Swarm"/>.</summary>
        public long Born;

        /// <summary>When its life is over, by the same.</summary>
        public long End;

        /// <summary>How many times faster its life goes than its age.</summary>
        public float Haste;

        /// <summary>How it was turned as it began, in radians with the clock.</summary>
        public float Turn;

        /// <summary>By how much it turns in a second.</summary>
        public float TurnSpeed;

        /// <summary>Whether it is not seen in this frame, as it flickers.</summary>
        public bool IsHidden;
    }
}

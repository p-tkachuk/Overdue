using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>One particle of a spray: how it began. Where it is and how it looks follows from that.</summary>
    internal struct Drop
    {
        public Vector3 Start;

        /// <summary>Where it goes more and more, in units after the first second.</summary>
        public Vector3 Aim;

        /// <summary>Where it goes evenly, in units a second.</summary>
        public Vector3 Push;

        /// <summary>In which sixtieth of a second of its spray it began.</summary>
        public long Born;

        /// <summary>How much of its alpha goes in a second. With 0 or less it stays for ever.</summary>
        public float Loss;

        /// <summary>By how many quarters its picture is turned.</summary>
        public int Quarters;
    }
}

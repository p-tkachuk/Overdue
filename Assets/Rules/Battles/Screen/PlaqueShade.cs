using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>The four colours by which a strip of a bar is shaded, from its top to its foot.</summary>
    internal readonly struct PlaqueShade
    {
        public static readonly PlaqueShade GREEN = new PlaqueShade(0x003000, 0x00FF00, 0x00A000, 0x003000);
        public static readonly PlaqueShade YELLOW = new PlaqueShade(0x343000, 0xFFFF00, 0xB0A000, 0x343000);
        public static readonly PlaqueShade RED = new PlaqueShade(0x300000, 0xFF0000, 0xA00000, 0x300000);

        /// <param name="top">Red, green and blue, a byte for each; the others too.</param>
        public PlaqueShade(int top, int upper, int lower, int foot)
        {
            Top = PlaqueColor.Of(top);
            Upper = PlaqueColor.Of(upper);
            Lower = PlaqueColor.Of(lower);
            Foot = PlaqueColor.Of(foot);
        }

        public Vector4 Top { get; }

        /// <summary>The brightest one, above the middle.</summary>
        public Vector4 Upper { get; }

        public Vector4 Lower { get; }

        public Vector4 Foot { get; }
    }
}

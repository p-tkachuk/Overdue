using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// How the lights of a level stand now. Held by the level; changed by who switches a light or makes one glow, and read
    /// by who draws.
    /// </summary>
    public sealed class Lights
    {
        /// <summary>The first number of the lamps that can be switched. Those below it flicker by themselves.</summary>
        public const int FIRST_SWITCHED = 32;

        /// <summary>Tenths of a second since the level began; flickering goes by them.</summary>
        public long Step { get; set; }

        /// <summary>The numbers of the lamps that are out, of those that can be switched.</summary>
        public ISet<int> Out { get; } = new HashSet<int>();

        /// <summary>The lights that are there for a while, such as a flash.</summary>
        public IList<Glow> Glows { get; } = new List<Glow>();
    }

    /// <summary>A light that is there for a while.</summary>
    public readonly struct Glow
    {
        /// <param name="color">Red, green and blue; 1 is full.</param>
        public Glow(Vector3 place, float reach, Vector3 color)
        {
            Place = place;
            Reach = reach;
            Color = color;
        }

        public Vector3 Place { get; }

        /// <summary>How far it reaches, in map units.</summary>
        public float Reach { get; }

        public Vector3 Color { get; }
    }
}

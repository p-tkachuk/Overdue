using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// One of the six sides of the box that the sky is painted on, and which way round its picture is there.
    /// </summary>
    internal sealed class SkySide
    {
        /// <summary>The sides in the order of <see cref="Sky.Pictures"/>.</summary>
        public static readonly IReadOnlyList<SkySide> ALL = new[]
        {
            new SkySide("rt", Vector3.UnitX, -Vector3.UnitY, Vector3.UnitZ),
            new SkySide("bk", Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
            new SkySide("lf", -Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ),
            new SkySide("ft", -Vector3.UnitY, -Vector3.UnitX, Vector3.UnitZ),
            new SkySide("up", Vector3.UnitZ, -Vector3.UnitY, -Vector3.UnitX),
            new SkySide("dn", -Vector3.UnitZ, -Vector3.UnitY, Vector3.UnitX),
        };

        private SkySide(string ending, Vector3 middle, Vector3 right, Vector3 top)
        {
            Ending = ending;
            Middle = middle;
            Right = right;
            Top = top;
        }

        /// <summary>How the names of its pictures end.</summary>
        public string Ending { get; }

        /// <summary>From the eye to its middle; one unit long, as the others are.</summary>
        public Vector3 Middle { get; }

        /// <summary>Where the right of its picture is.</summary>
        public Vector3 Right { get; }

        /// <summary>Where the top of its picture is.</summary>
        public Vector3 Top { get; }
    }
}

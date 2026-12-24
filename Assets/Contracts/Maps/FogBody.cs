using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// A body that is fog. Its faces are drawn after everything else, in one colour that is added to what is behind, from
    /// both sides, wherever nothing nearer hides them. The fog that is everywhere changes its colour too.
    /// </summary>
    /// <remarks>
    /// How strongly the colour is added at a corner: its <see cref="FogCorner.Strength"/> less the pulse of the moment,
    /// limited to 0 and 1, and then less <see cref="Fade"/>, but not below 0.
    /// </remarks>
    public sealed class FogBody
    {
        public FogBody(
            int body, Vector3 color, IReadOnlyList<FogCorner> corners, IReadOnlyList<int> triangles, float fade,
            IReadOnlyList<float> pulse)
        {
            Body = body;
            Color = color;
            Corners = corners;
            Triangles = triangles;
            Fade = fade;
            Pulse = pulse;
        }

        /// <summary>The index of the body.</summary>
        public int Body { get; }

        /// <summary>Red, green and blue, where 1 is full.</summary>
        public Vector3 Color { get; }

        public IReadOnlyList<FogCorner> Corners { get; }

        /// <summary>Three indices of corners for each triangle.</summary>
        public IReadOnlyList<int> Triangles { get; }

        public float Fade { get; }

        /// <summary>
        /// What is taken from the strength of every corner in each tenth of a second, counted from the beginning of the
        /// level and anew after the last one; empty for a fog that does not pulse.
        /// </summary>
        public IReadOnlyList<float> Pulse { get; }
    }

    /// <summary>A corner of a fog's faces.</summary>
    public readonly struct FogCorner
    {
        public FogCorner(Vector3 place, float strength)
        {
            Place = place;
            Strength = strength;
        }

        public Vector3 Place { get; }

        public float Strength { get; }
    }
}

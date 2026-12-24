using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>A flat piece of a map that is drawn, seen from its front only. It never changes.</summary>
    public sealed class Face
    {
        public Face(
            int number, int body, Surface surface, IReadOnlyList<Corner> corners, IReadOnlyList<int> triangles,
            Vector3 middle, int lightWidth, int lightHeight)
        {
            Number = number;
            Body = body;
            Surface = surface;
            Corners = corners;
            Triangles = triangles;
            Middle = middle;
            LightWidth = lightWidth;
            LightHeight = lightHeight;
        }

        /// <summary>Its number in the map's file.</summary>
        public int Number { get; }

        /// <summary>The index of the body it belongs to; 0 is the world.</summary>
        public int Body { get; }

        /// <summary>How it looks. Faces that look the same have the same object.</summary>
        public Surface Surface { get; }

        public IReadOnlyList<Corner> Corners { get; }

        /// <summary>Three indices of corners for each triangle, clockwise as seen from the front.</summary>
        public IReadOnlyList<int> Triangles { get; }

        /// <summary>The average of the corners of its outline. By this, faces that are seen through are sorted.</summary>
        public Vector3 Middle { get; }

        /// <summary>The size of its lightmap in samples; 0 when it has none and is drawn as if in full light.</summary>
        public int LightWidth { get; }

        public int LightHeight { get; }
    }

    /// <summary>A corner of a triangle of a face.</summary>
    public readonly struct Corner
    {
        public Corner(Vector3 place, Vector2 onPicture, Vector2 onLight)
        {
            Place = place;
            OnPicture = onPicture;
            OnLight = onLight;
        }

        public Vector3 Place { get; }

        /// <summary>
        /// Where it is on the picture, in pixels to the right and down from the top left corner. Pictures are repeated.
        /// </summary>
        public Vector2 OnPicture { get; }

        /// <summary>
        /// Where it is on the lightmap, in samples to the right and down: (0.5, 0.5) is the middle of the first sample.
        /// Nothing when the face has none.
        /// </summary>
        public Vector2 OnLight { get; }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// How the samples of a face's lightmap lie on it: one for every 16 pixels of its picture, whatever the picture's
    /// size.
    /// </summary>
    internal sealed class LightGrid
    {
        /// <summary>Pixels from one sample to the next.</summary>
        public const float STEP = 16f;

        private const double MIDDLE = 0.5;

        private readonly Vector4 across;
        private readonly Vector4 down;
        private readonly double firstColumn;
        private readonly double firstRow;

        public LightGrid(FileFinish finish, IReadOnlyList<Vector3> outline)
        {
            across = finish.Across;
            down = finish.Down;
            (firstColumn, Width) = Measure(across, outline);
            (firstRow, Height) = Measure(down, outline);
        }

        /// <summary>
        /// How many samples are beside each other. In a damaged map it can be any number, or none at all.
        /// </summary>
        public double Width { get; }

        /// <summary>How many samples are below each other.</summary>
        public double Height { get; }

        /// <summary>A point's place on the lightmap, in samples from the middle of the first one.</summary>
        public (double Column, double Row) Locate(double x, double y, double z) => (
            PicturePlace.Along(across, x, y, z) / STEP - firstColumn,
            PicturePlace.Along(down, x, y, z) / STEP - firstRow);

        /// <summary>
        /// The same for a point below somebody. It goes by the pixel it is on, which on both sides of the picture's first
        /// one is the next towards that.
        /// </summary>
        public (double Column, double Row) LocatePixel(double x, double y, double z) => (
            Math.Truncate(PicturePlace.Along(across, x, y, z)) / STEP - firstColumn,
            Math.Truncate(PicturePlace.Along(down, x, y, z)) / STEP - firstRow);

        /// <summary>Whether a place lies nowhere before the first sample or beyond the last one.</summary>
        public bool Covers(double column, double row) =>
            column >= 0 && column <= Width - 1 && row >= 0 && row <= Height - 1;

        /// <summary>A corner's place as <see cref="Corner.OnLight"/> has it.</summary>
        public Vector2 OnLight(Vector3 place)
        {
            (double column, double row) = Locate(place.X, place.Y, place.Z);
            return new Vector2((float)(column + MIDDLE), (float)(row + MIDDLE));
        }

        /// <summary>The picture's two axes as they lie on a face, in pixels a unit.</summary>
        /// <param name="normal">That of the face's plane.</param>
        public (Vector3 Across, Vector3 Down) AxesOn(Vector3 normal) =>
            (OnPlane(across, normal), OnPlane(down, normal));

        private static Vector3 OnPlane(Vector4 axis, Vector3 normal)
        {
            var direction = new Vector3(axis.X, axis.Y, axis.Z);
            return direction - normal * Vector3.Dot(direction, normal);
        }

        // The size decides where in the file the next lightmap begins. It comes out right when each place is rounded to
        // a float once, before it is divided.
        private static (double First, double Count) Measure(Vector4 axis, IReadOnlyList<Vector3> outline)
        {
            float lowest = float.PositiveInfinity;
            float highest = float.NegativeInfinity;
            for (int corner = 0; corner < outline.Count; corner++)
            {
                float place = PicturePlace.Along(axis, outline[corner]);
                lowest = Math.Min(lowest, place);
                highest = Math.Max(highest, place);
            }

            double first = Math.Floor(lowest / STEP);
            return (first, Math.Ceiling(highest / STEP) - first + 1);
        }
    }
}

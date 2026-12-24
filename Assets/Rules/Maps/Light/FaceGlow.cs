using System;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// What a glow does to one face: a round spot around the point of the face's plane that is next to it.
    /// </summary>
    internal readonly struct FaceGlow
    {
        // The light ends this far before the glow's reach, where it is still this strong.
        private const float EDGE = 64f;

        private readonly Vector3 color;

        // The light in the middle of the spot, and how far the spot goes.
        private readonly float rest;
        private readonly float size;

        // The middle of the spot, in pixels of the picture from the first sample.
        private readonly float across;
        private readonly float down;

        private FaceGlow(Vector3 color, float rest, float across, float down)
        {
            this.color = color;
            this.rest = rest;
            size = rest - EDGE;
            this.across = across;
            this.down = down;
        }

        /// <returns>Whether any sample of the face gets light from it.</returns>
        public static bool TryCreate(Glow glow, LitFace face, out FaceGlow spot)
        {
            spot = default;
            float height = Vector3.Dot(face.Plane.Normal, glow.Place) - face.Plane.Distance;
            float rest = glow.Reach - Math.Abs(height);

            // Written so that a number that is none is no light either.
            if (!(rest >= EDGE))
            {
                return false;
            }

            Vector3 middle = glow.Place - face.Plane.Normal * height;
            (double column, double row) = face.Light.Grid.Locate(middle.X, middle.Y, middle.Z);
            spot = new FaceGlow(
                glow.Color, rest, (float)(column * LightGrid.STEP), (float)(row * LightGrid.STEP));

            // The sample that is nearest to the middle gets light, or none does.
            double nearestColumn = Math.Max(0, Math.Min(Math.Round(column), face.Light.Width - 1));
            double nearestRow = Math.Max(0, Math.Min(Math.Round(row), face.Light.Height - 1));
            return spot.Reaches((int)nearestColumn, (int)nearestRow);
        }

        /// <summary>What a sample gets from it, 255 being full.</summary>
        public Vector3 LightOn(int column, int row)
        {
            float way = Way(column, row);
            return way < size ? color * (rest - way) : Vector3.Zero;
        }

        private bool Reaches(int column, int row) => Way(column, row) < size;

        private float Way(int column, int row)
        {
            float right = column * LightGrid.STEP - across;
            float below = row * LightGrid.STEP - down;
            return MathF.Sqrt(right * right + below * below);
        }
    }
}

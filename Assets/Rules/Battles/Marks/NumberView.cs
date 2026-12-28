using System.Numerics;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>Works out where on the screen a place of the level is seen.</summary>
    internal readonly struct NumberView
    {
        private const double MIDDLE_X = 320.0, MIDDLE_Y = 240.0;

        // A place has to be so far ahead at an angle of view of 1 degree, and less at a wider one.
        private const double NEAREST = 180.0;

        private readonly Vector3 eye;
        private readonly Vector3 ahead;
        private readonly Vector3 right;
        private readonly Vector3 up;
        private readonly double scale;
        private readonly double nearest;

        public NumberView(Eye eye)
        {
            this.eye = eye.Place;
            var sine = new Vector3(
                (float)MarkAngles.Sine(eye.Angles.X), (float)MarkAngles.Sine(eye.Angles.Y),
                (float)MarkAngles.Sine(eye.Angles.Z));
            var cosine = new Vector3(
                (float)MarkAngles.Cosine(eye.Angles.X), (float)MarkAngles.Cosine(eye.Angles.Y),
                (float)MarkAngles.Cosine(eye.Angles.Z));

            // With the pitch and the yaw alone, and then turned about where it looks.
            ahead = new Vector3(cosine.X * cosine.Y, cosine.X * sine.Y, -sine.X);
            var level = new Vector3(sine.Y, -cosine.Y, 0f);
            var upright = new Vector3(sine.X * cosine.Y, sine.X * sine.Y, cosine.X);
            right = level * cosine.Z - upright * sine.Z;
            up = upright * cosine.Z + level * sine.Z;

            scale = MIDDLE_X / MarkAngles.Tangent(eye.FieldOfView / 2.0);
            nearest = NEAREST / eye.FieldOfView;
        }

        /// <summary>The point of the screen, which can be beside it, cut to whole numbers.</summary>
        /// <returns>False when the place is behind the eye or too near to it.</returns>
        public bool TryFind(Vector3 place, out int x, out int y)
        {
            Vector3 way = place - eye;
            double far = Vector3.Dot(way, ahead);
            x = y = 0;
            if (far < nearest)
            {
                return false;
            }

            // As floats, so that what is a whole number but for the last digits is one.
            x = (int)(float)(MIDDLE_X + scale * Vector3.Dot(way, right) / far);
            y = (int)(float)(MIDDLE_Y - scale * Vector3.Dot(way, up) / far);
            return true;
        }
    }
}

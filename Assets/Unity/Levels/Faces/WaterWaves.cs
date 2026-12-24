using System;
using Overdue.Unity.Space;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The waves of water. Their height at a corner is the sum of three sines, each four units high: one goes along X
    /// with the time, one along Y, and one stands still. The shader puts them together; here is what it takes for it.
    /// </summary>
    internal static class WaterWaves
    {
        /// <summary>The brightness of water that its waves shade, and what a unit of their height adds.</summary>
        public static readonly Vector4 SHADE = new Vector4(0.5f, 0.01f, 0f, 0f);

        // The three sines together.
        private const float HIGHEST = 12f;

        // Radians for a unit along X and along Y, and for a second.
        private const double ALONG_X = 0.01;
        private const double ALONG_Y = 0.07;
        private const double TIME_ALONG_X = 1.5;
        private const double TIME_ALONG_Y = 3;
        private const double TIME_OF_RIPPLE = 0.25;

        /// <summary>
        /// What a corner needs: the angles of the two waves that move at the time 0, and the sine of the one that
        /// stands still. That one's angle is too large for the numbers of a graphics card.
        /// </summary>
        public static Vector3 AtCorner(System.Numerics.Vector3 place) => new Vector3(
            (float)(ALONG_X * place.X), (float)(ALONG_Y * place.Y), (float)Math.Sin((double)place.X * place.Y / 2));

        /// <summary>
        /// The angles that the time adds: to the waves along X and Y, and to the ripples of the picture.
        /// </summary>
        public static Vector4 PhasesAt(double seconds) => new Vector4(
            Angle(seconds * TIME_ALONG_X), Angle(seconds * TIME_ALONG_Y), Angle(seconds * TIME_OF_RIPPLE), 0f);

        /// <summary>
        /// How many meters a unit of the waves' height lifts the water, and how many it is lifted besides.
        /// </summary>
        /// <param name="wave">Of the surface.</param>
        /// <param name="swell">Of a quake, which lifts only water with waves; 0 for none.</param>
        public static Vector4 Lift(float wave, float swell)
        {
            if (wave <= 0)
            {
                return Vector4.zero;
            }

            float byHeight = wave + Mathf.Max(swell, 0f);
            float besides = 2 * Mathf.Max(swell, 0f) / wave;
            return new Vector4(MapSpace.ToUnityLength(byHeight), MapSpace.ToUnityLength(besides), 0f, 0f);
        }

        /// <summary>The most meters that a lift moves a corner up or down.</summary>
        public static float MostOf(Vector4 lift) => HIGHEST * Mathf.Abs(lift.x) + Mathf.Abs(lift.y);

        private static float Angle(double radians) => (float)(radians % (2 * Math.PI));
    }
}

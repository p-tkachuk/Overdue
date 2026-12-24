using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    internal static class RandomSpread
    {
        /// <summary>
        /// Anything up to a most, one way or the other, for each axis by itself and all equally likely.
        /// </summary>
        /// <param name="random">Gives a new number from 0 to 1 at each call.</param>
        public static Vector3 Within(Vector3 most, Func<float> random) =>
            new Vector3(most.X * EitherWay(random), most.Y * EitherWay(random), most.Z * EitherWay(random));

        private static float EitherWay(Func<float> random) => 2f * random() - 1f;
    }
}

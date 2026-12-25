using System.Numerics;
using Overdue.Chance;

namespace Overdue.Particles
{
    /// <summary>What smoke and sparks ask of the dice.</summary>
    internal static class ChanceExtensions
    {
        private const float ALL = 100f;

        /// <summary>A number between two, each as likely as the next.</summary>
        public static float Between(this Dice dice, float least, float most) => least + (most - least) * dice.Share();

        /// <summary>A place in a box, even along each axis.</summary>
        public static Vector3 Between(this Dice dice, Vector3 lowest, Vector3 highest) => new Vector3(
            dice.Between(lowest.X, highest.X), dice.Between(lowest.Y, highest.Y), dice.Between(lowest.Z, highest.Z));

        /// <summary>Whether something comes about that does so in as many of a hundred cases.</summary>
        public static bool Happens(this Dice dice, float percent) => dice.Share() * ALL < percent;
    }
}

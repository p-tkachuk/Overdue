using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Where on the screen the plaques belong, and where the icons above them are.</summary>
    internal static class PlaquePlaces
    {
        /// <summary>The top of every plaque.</summary>
        public const int TOP = 397;

        /// <summary>The top of every icon.</summary>
        public const int ICON_TOP = 363;

        private const int LEFT_OF_ONE = 220, LEFT_OF_TWO = 115, LEFT_OF_THREE = 10;
        private const int PLAQUE_STEP = 210;
        private const int ICON_INDENT = 2, ICON_STEP = 33;

        /// <summary>The left side of a plaque.</summary>
        /// <param name="place">From the left, from 0.</param>
        /// <param name="all">How many plaques there are.</param>
        public static int Left(int place, int all) => PLAQUE_STEP * place + all switch
        {
            1 => LEFT_OF_ONE,
            2 => LEFT_OF_TWO,
            _ => LEFT_OF_THREE,
        };

        /// <summary>From where a plaque comes, below the screen, however many there are.</summary>
        public static Vector2 Start(int place) => place switch
        {
            0 => new Vector2(10f, 617f),
            1 => new Vector2(220f, 517f),
            _ => new Vector2(430f, 717f),
        };

        /// <summary>The left side of an icon.</summary>
        /// <param name="plaqueLeft">That of the plaque over which the icons are.</param>
        /// <param name="place">From the left, from 0.</param>
        public static int IconLeft(int plaqueLeft, int place) => plaqueLeft + ICON_INDENT + ICON_STEP * place;
    }
}

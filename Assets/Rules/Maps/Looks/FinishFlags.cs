namespace Overdue.Maps
{
    /// <summary>The flags of <see cref="FileFinish.Flags"/> that matter for how a face looks.</summary>
    internal static class FinishFlags
    {
        /// <summary>On the world: through it one looks at the sky.</summary>
        public const uint SKY = 0x4;

        /// <summary>Water, lava or slime.</summary>
        public const uint WATER = 0x8;

        /// <summary>Seen through, and hides a third of what is behind it.</summary>
        public const uint THIN = 0x10;

        /// <summary>Seen through, and hides two thirds of what is behind it.</summary>
        public const uint THICK = 0x20;

        /// <summary>Not drawn, unless it is <see cref="SKY"/> too.</summary>
        public const uint HIDDEN = 0x80;

        /// <summary>Water that does not move up and down.</summary>
        public const uint STILL = 0x40000;

        /// <summary>The picture moves along the face.</summary>
        public const uint DRIFTS = 0x200000;

        /// <summary>Water of half the strength.</summary>
        public const uint HALF_STRENGTH = 0x10000000;

        /// <summary>Water whose strength is a quarter less.</summary>
        public const uint QUARTER_LESS = 0x20000000;

        /// <summary>On a body other than the world: a side of fog.</summary>
        public const uint FOG = 0x40000000;

        public static bool Has(uint flags, uint flag) => (flags & flag) != 0;
    }
}

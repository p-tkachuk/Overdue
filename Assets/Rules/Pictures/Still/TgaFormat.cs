namespace Overdue.Pictures
{
    /// <summary>The header of a TGA file, and what the game's files have in it.</summary>
    internal static class TgaFormat
    {
        public const int HEADER_SIZE = 18;

        // Where the header has what.
        public const int REMARK_LENGTH_AT = 0;
        public const int PALETTE_KIND_AT = 1;
        public const int KIND_AT = 2;
        public const int WIDTH_AT = 12;
        public const int HEIGHT_AT = 14;
        public const int BITS_AT = 16;
        public const int ORDER_AT = 17;

        public const int NO_PALETTE = 0;
        public const int PLAIN_COLOR = 2;
        public const int PACKED_COLOR = 10;
        public const int COLOR_BITS = 24;
        public const int COLOR_ALPHA_BITS = 32;

        /// <summary>These bits are set when the rows begin at the right, or the top one comes first.</summary>
        public const int OTHER_ORDER = 0x30;

        /// <summary>Blue, green and red.</summary>
        public const int COLOR_SIZE = 3;
    }
}

namespace Overdue.Painting
{
    /// <summary>The colours of bars of figures.</summary>
    internal static class BarShades
    {
        /// <summary>Of a bar with nothing in it.</summary>
        public static readonly BarShade EMPTY = Grey(5, 32, 16);

        /// <summary>Of what has been lost.</summary>
        public static readonly BarShade LOST = Grey(32, 64, 128);

        /// <summary>Of a mark on what is or was there, and of one beyond it.</summary>
        public static readonly BarShade DARK_MARK = Grey(1, 48, 128);
        public static readonly BarShade BRIGHT_MARK = Grey(48, 160, 255);

        private static readonly BarShade RED = new BarShade(
            ControlColors.Of(48, 0, 0), ControlColors.Of(160, 0, 0), ControlColors.Of(255, 0, 0));

        private static readonly BarShade ORANGE = new BarShade(
            ControlColors.Of(48, 25, 0), ControlColors.Of(160, 80, 0), ControlColors.Of(255, 128, 0));

        private static readonly BarShade DARK_GREEN = new BarShade(
            ControlColors.Of(0, 32, 0), ControlColors.Of(0, 64, 0), ControlColors.Of(0, 160, 0));

        private static readonly BarShade GREEN = new BarShade(
            ControlColors.Of(0, 48, 0), ControlColors.Of(0, 160, 0), ControlColors.Of(0, 255, 0));

        private static readonly BarShade BRIGHT_GREEN = new BarShade(
            ControlColors.Of(0, 128, 0), ControlColors.Of(0, 192, 0), ControlColors.Of(0, 255, 0));

        // From these shares on a bar is no longer nearly empty, and nearly full.
        private const float A_QUARTER = 0.25f;
        private const float THREE_QUARTERS = 0.75f;

        /// <param name="share">How much of the most the value is; 1 for all of it.</param>
        public static BarShade ByShare(float share)
        {
            if (share < A_QUARTER)
            {
                return RED;
            }

            return share < THREE_QUARTERS ? DARK_GREEN : GREEN;
        }

        /// <param name="grade">From 0 for the worst to <see cref="BarReading.BEST_GRADE"/>.</param>
        public static BarShade ByGrade(int grade) => grade switch
        {
            0 => RED,
            1 => ORANGE,
            2 => BarShade.USUAL,
            3 => DARK_GREEN,
            4 => GREEN,
            _ => BRIGHT_GREEN,
        };

        private static BarShade Grey(int rim, int between, int middle) => new BarShade(
            ControlColors.Of(rim, rim, rim), ControlColors.Of(between, between, between),
            ControlColors.Of(middle, middle, middle));
    }
}

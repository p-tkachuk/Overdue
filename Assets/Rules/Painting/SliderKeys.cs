using System;

namespace Overdue.Painting
{
    /// <summary>Which number a slider has after a key.</summary>
    internal static class SliderKeys
    {
        private const int TENTHS = 10;
        private const int DIGITS = 10;

        /// <summary>The number, which can be the same as before; null when a slider does not go by the key.</summary>
        public static int? NumberAfter(NumberSlider slider, string key, HeldKeys held)
        {
            long number = (long)slider.Bar.Value;
            long most = slider.Most();
            bool hasControl = (held & HeldKeys.Control) != 0;
            long step = hasControl ? 1 : most / TENTHS;
            switch (key)
            {
                case "+":
                case "=":
                case "KP_PLUS":
                case "RIGHTARROW":
                    return Within(most, number + step);
                case "-":
                case "KP_MINUS":
                case "LEFTARROW":
                    return Within(most, number - step);
                default:
                    if (!IsDigit(key) || !(hasControl || slider.TakesDigits))
                    {
                        return null;
                    }

                    int digit = key[0] - '0';
                    return Within(most, hasControl ? Tenths(most, digit) : WithDigit(number, digit, most));
            }
        }

        private static bool IsDigit(string key) => key != null && key.Length == 1 && key[0] >= '0' && key[0] <= '9';

        // The key 0 stands behind the 9, for all ten.
        private static long Tenths(long most, int digit) => digit == 0 ? most : most * digit / TENTHS;

        // As if it were typed behind the others. The first ones go away until the rest fits.
        private static long WithDigit(long number, int digit, long most)
        {
            long longer = number * DIGITS + digit;
            long first = 1;
            while (longer / first >= DIGITS)
            {
                first *= DIGITS;
            }

            for (; longer > most && first > 0; first /= DIGITS)
            {
                longer %= first;
            }

            return longer;
        }

        private static int Within(long most, long number) => (int)Math.Max(0, Math.Min(number, most));
    }
}

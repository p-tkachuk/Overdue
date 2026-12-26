using System;
using System.Globalization;
using System.Numerics;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Writes numbers with a fixed count of digits behind the point, rounded as C does it. .NET rounds in other ways,
    /// and not everywhere in the same.
    /// </summary>
    internal static class FixedPoint
    {
        private const int TEN = 10;

        // How a double lies in its 64 bits: the digits, then by which power of 2 they are multiplied, then the sign.
        private const int DIGIT_BITS = 52;
        private const long DIGITS = (1L << DIGIT_BITS) - 1;
        private const int POWER = 0x7FF;
        private const int POWER_OF_ONE = 1023;

        /// <param name="places">How many digits stand behind the point.</param>
        public static string Write(double number, int places)
        {
            if (double.IsNaN(number) || double.IsInfinity(number))
            {
                return number.ToString(CultureInfo.InvariantCulture);
            }

            string digits = Scaled(number, BigInteger.Pow(TEN, places)).ToString(CultureInfo.InvariantCulture)
                .PadLeft(places + 1, '0');
            string text = places == 0 ? digits : digits.Insert(digits.Length - places, ".");
            return BitConverter.DoubleToInt64Bits(number) < 0 ? "-" + text : text;
        }

        // The size of a number, multiplied and rounded. What lies just between two goes to the even one.
        private static BigInteger Scaled(double number, BigInteger by)
        {
            long bits = BitConverter.DoubleToInt64Bits(number);
            int power = (int)(bits >> DIGIT_BITS) & POWER;
            long digits = bits & DIGITS;

            // Only the smallest numbers do not have a 1 before their digits.
            BigInteger scaled = by * (power == 0 ? digits : digits | (1L << DIGIT_BITS));
            int shift = Math.Max(power, 1) - POWER_OF_ONE - DIGIT_BITS;
            if (shift >= 0)
            {
                return scaled << shift;
            }

            BigInteger whole = scaled >> -shift;
            BigInteger rest = scaled - (whole << -shift);
            int isMoreThanHalf = rest.CompareTo(BigInteger.One << (-shift - 1));
            return isMoreThanHalf > 0 || (isMoreThanHalf == 0 && !whole.IsEven) ? whole + 1 : whole;
        }
    }
}

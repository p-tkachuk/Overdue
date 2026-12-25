using System;
using System.Globalization;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>What a row of digits says of a spray. It never changes.</summary>
    internal sealed class SprayRow
    {
        private const int LEAST_LENGTH = 41;
        private const float HUNDREDTH = 0.01f;
        private const float TENTH = 0.1f;

        // Where the fields begin, and how long they are.
        private const int COLOR_AT = 0;
        private const int ALPHA_AT = 6;
        private const int LOSS_AT = 8;
        private const int SPEED_AT = 10;
        private const int MOST_AT = 12;
        private const int PAUSE_AT = 14;
        private const int SIZE_AT = 17;
        private const int SPREAD_AT = 20;
        private const int NUMBER_AT = 22;
        private const int GROWTH_AT = 23;
        private const int SECOND_COLOR_AT = 25;
        private const int PICTURE_AT = 31;
        private const int BITS_AT = 33;
        private const int ROLL_AT = 44;
        private const int USUAL_LENGTH = 2;
        private const int LONG_LENGTH = 3;
        private const int BITS_LENGTH = 8;

        // The roll that is none, and what one more makes, in degrees a second.
        private const int NO_ROLL = 50;
        private const float DEGREES_OF_ROLL = 20f;

        private SprayRow(string digits)
        {
            Color = ColorAt(digits, COLOR_AT);
            SecondColor = ColorAt(digits, SECOND_COLOR_AT);
            Bits = (SprayBits)NumberAt(digits, BITS_AT, BITS_LENGTH, NumberStyles.AllowHexSpecifier);
            Alpha = NumberAt(digits, ALPHA_AT) * HUNDREDTH;
            Loss = NumberAt(digits, LOSS_AT) * HUNDREDTH;
            Speed = NumberAt(digits, SPEED_AT);
            Most = (int)NumberAt(digits, MOST_AT);
            Pause = (int)NumberAt(digits, PAUSE_AT, LONG_LENGTH);
            Size = NumberAt(digits, SIZE_AT, LONG_LENGTH) * TENTH;
            Spread = NumberAt(digits, SPREAD_AT);
            Number = (int)NumberAt(digits, NUMBER_AT, 1) + 1;
            Growth = NumberAt(digits, GROWTH_AT);
            Picture = (int)NumberAt(digits, PICTURE_AT);
            Roll = ((int)NumberAt(digits, ROLL_AT) - NO_ROLL) * DEGREES_OF_ROLL * Axes.DEGREE;
        }

        /// <summary>Red, green and blue, from 0 to 1.</summary>
        public Vector3 Color { get; }

        public Vector3 SecondColor { get; }

        /// <summary>From 0 to 1, as it begins.</summary>
        public float Alpha { get; }

        /// <summary>
        /// How much of the alpha goes in a second, before chance makes it less and <see cref="SprayBits.FadesFast"/>
        /// makes it more.
        /// </summary>
        public float Loss { get; }

        public float Speed { get; }

        /// <summary>By which it is held down how many come out.</summary>
        public int Most { get; }

        /// <summary>From batch to batch, in milliseconds.</summary>
        public int Pause { get; }

        /// <summary>In units.</summary>
        public float Size { get; }

        /// <summary>How much goes by chance.</summary>
        public float Spread { get; }

        /// <summary>How many a batch has.</summary>
        public int Number { get; }

        public float Growth { get; }

        /// <summary>Which picture of the table it has.</summary>
        public int Picture { get; }

        public SprayBits Bits { get; }

        /// <summary>How far its squares turn in a second, with the clock and in radians.</summary>
        public float Roll { get; }

        /// <summary>Whether all comes out at once, and nothing more after that.</summary>
        public bool IsBurst => Has(SprayBits.Scatters) && Has(SprayBits.BurstsOrEndsBelow);

        /// <summary>Whether what falls is gone at the bottom of its box, when it has one.</summary>
        public bool EndsBelow => !Has(SprayBits.Scatters) && Has(SprayBits.BurstsOrEndsBelow);

        /// <returns>Null for a row that is too short to say anything.</returns>
        public static SprayRow Read(string digits) =>
            digits == null || digits.Length < LEAST_LENGTH ? null : new SprayRow(digits);

        public bool Has(SprayBits bit) => (Bits & bit) != 0;

        private static Vector3 ColorAt(string digits, int at) => HUNDREDTH * new Vector3(
            NumberAt(digits, at), NumberAt(digits, at + USUAL_LENGTH), NumberAt(digits, at + 2 * USUAL_LENGTH));

        // What is no digit ends its field, and what is behind the end of the row is no digit.
        private static uint NumberAt(
            string digits, int at, int length = USUAL_LENGTH, NumberStyles style = NumberStyles.None)
        {
            int end = Math.Min(at, digits.Length);
            while (end < digits.Length && end < at + length && IsDigit(digits[end], style))
            {
                end++;
            }

            string field = digits.Substring(Math.Min(at, end), end - Math.Min(at, end));
            return field.Length > 0 ? uint.Parse(field, style, CultureInfo.InvariantCulture) : 0;
        }

        private static bool IsDigit(char letter, NumberStyles style) => (letter >= '0' && letter <= '9')
            || (style == NumberStyles.AllowHexSpecifier
                && ((letter >= 'A' && letter <= 'F') || (letter >= 'a' && letter <= 'f')));
    }
}

namespace Overdue.Basics
{
    /// <summary>
    /// The number that a text begins with, with a sign and a fraction if it has them, whatever stands behind it: 10 for
    /// "10.0'", 0 for a text that begins with none. A point is a point whatever the computer's language is.
    /// </summary>
    public static class LeadingNumber
    {
        private const double TEN = 10.0;

        public static double Of(string text)
        {
            int at = 0;
            while (at < text.Length && char.IsWhiteSpace(text[at]))
            {
                at++;
            }

            bool isNegative = at < text.Length && text[at] == '-';
            if (isNegative || (at < text.Length && text[at] == '+'))
            {
                at++;
            }

            double digits = 0.0;
            for (; at < text.Length && IsDigit(text[at]); at++)
            {
                digits = digits * TEN + (text[at] - '0');
            }

            double places = 1.0;
            if (at < text.Length && text[at] == '.')
            {
                for (at++; at < text.Length && IsDigit(text[at]); at++)
                {
                    digits = digits * TEN + (text[at] - '0');
                    places *= TEN;
                }
            }

            return (isNegative ? -digits : digits) / places;
        }

        private static bool IsDigit(char letter) => letter >= '0' && letter <= '9';
    }
}

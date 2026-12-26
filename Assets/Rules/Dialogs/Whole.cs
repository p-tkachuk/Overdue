using System;
using System.Globalization;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>Makes whole numbers of others.</summary>
    internal static class Whole
    {
        private const double HALF = 0.5;

        /// <summary>
        /// A number without what stands behind its point. One that is too large becomes the largest, and what is none
        /// becomes 0.
        /// </summary>
        public static int Of(double number) =>
            double.IsNaN(number) ? 0 : (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, number));

        /// <summary>The whole number that a text begins with; 0 for none.</summary>
        public static int Of(string text) => Of(LeadingNumber.Of(text));

        /// <summary>The nearest one, and of two that are as near the higher.</summary>
        public static int Nearest(double number) => Of(Math.Floor(number + HALF));

        public static string Write(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}

using System;

namespace Overdue.Shops
{
    /// <summary>Whole numbers that stay within what they can hold, whatever the data or a save has brought.</summary>
    internal static class Numbers
    {
        /// <summary>The nearest number that there is.</summary>
        public static int Limited(long number) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, number));

        /// <summary>A number without its fraction; 0 for one that is none.</summary>
        public static int Cut(float number) =>
            float.IsNaN(number) ? 0 : (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)number));
    }
}

using System;

namespace Overdue.Battles
{
    /// <summary>Raises and lowers figures that have a limit.</summary>
    internal static class Limited
    {
        /// <summary>Up to the most. What is above that already stays as it is.</summary>
        public static float Raise(float figure, float by, float most) =>
            figure >= most ? figure : Math.Min(most, figure + by);

        /// <summary>Down to 0.</summary>
        public static float Lower(float figure, float by) => Math.Max(0f, figure - by);
    }
}

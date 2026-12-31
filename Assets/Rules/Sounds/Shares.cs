using System;

namespace Overdue.Sounds
{
    /// <summary>Numbers that count between 0 and 1.</summary>
    internal static class Shares
    {
        private const float STEPS = 255f;

        /// <summary>The number, or the end of the range that it is beyond. What is no number is 0.</summary>
        public static float Of(float number) => number > 0f ? Math.Min(number, 1f) : 0f;

        /// <summary>
        /// A volume as the game hands on that of what somebody is heard with by itself or in a scene: the step at or
        /// below it.
        /// </summary>
        public static float InSteps(float volume) => MathF.Truncate(Of(volume) * STEPS) / STEPS;
    }
}

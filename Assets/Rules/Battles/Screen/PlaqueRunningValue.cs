using System;

namespace Overdue.Battles
{
    /// <summary>What a bar shows of a value: it runs after it.</summary>
    internal sealed class PlaqueRunningValue
    {
        private const float SHARE_IN_SECOND = 0.3f;

        public PlaqueRunningValue(float value) => Value = value;

        public float Value { get; private set; }

        /// <param name="to">Where it runs, and not past it.</param>
        /// <param name="most">The value of a full bar, by which it is as fast in every bar.</param>
        public void Run(float to, float most, float seconds)
        {
            float step = SHARE_IN_SECOND * most * seconds;
            Value = Value < to ? Math.Min(Value + step, to) : Math.Max(Value - step, to);
        }
    }
}

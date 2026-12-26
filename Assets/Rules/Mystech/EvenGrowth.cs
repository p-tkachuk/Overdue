using System;

namespace Overdue.Mystech
{
    /// <summary>
    /// Something that grows with something else, and evenly between a few steps that are known. Before the first step
    /// and after the last it stays what it is there.
    /// </summary>
    internal sealed class EvenGrowth
    {
        private readonly double[] steps;
        private readonly double[] values;

        /// <param name="steps">They rise.</param>
        /// <param name="values">What there is at each step.</param>
        public EvenGrowth(double[] steps, double[] values)
        {
            this.steps = steps;
            this.values = values;
        }

        /// <summary>The number of the last step that is reached, from 0 on; -1 for none.</summary>
        public int LastReached(double at) => Array.FindLastIndex(steps, step => step <= at);

        public double At(double at)
        {
            int last = LastReached(at);
            if (last < 0)
            {
                return values[0];
            }

            int next = last + 1;
            return next == steps.Length
                ? values[last]
                : values[last] + (values[next] - values[last]) * (at - steps[last]) / (steps[next] - steps[last]);
        }
    }
}

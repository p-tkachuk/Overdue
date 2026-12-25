using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>The rows of one word of a script while it is read.</summary>
    internal sealed class RowDraft
    {
        // The time is behind the word, and then something that says nothing.
        private const int TIME_AT = 1;
        private const int VALUES_AT = 3;

        private readonly int count;
        private readonly Func<double[], Vector4> value;
        private readonly double least;
        private readonly List<int> times = new List<int>();
        private readonly List<Vector4> values = new List<Vector4>();

        /// <param name="count">How many numbers a row has.</param>
        /// <param name="value">Makes of them what is kept.</param>
        /// <param name="least">What the first of them has to be at least.</param>
        public RowDraft(int count, Func<double[], Vector4> value, double least = double.MinValue)
        {
            this.count = count;
            this.value = value;
            this.least = least;
        }

        /// <summary>Takes a line as the next row.</summary>
        /// <returns>False when it lacks a number, or has one that cannot be.</returns>
        public bool TryTake(in ScriptLine line)
        {
            if (!line.TryReadNumbers(TIME_AT, 1, 0, out double[] time)
                || !line.TryReadNumbers(VALUES_AT, count, 0, out double[] numbers) || numbers[0] < least)
            {
                return false;
            }

            times.Add(ScriptSettings.Whole(time[0]));
            values.Add(value(numbers));
            return true;
        }

        /// <summary>The rows; without any it is always the same.</summary>
        public Rows FinishOr(Vector4 usual) => times.Count > 0 ? Finish() : new Rows(usual);

        public Rows Finish() => new Rows(times, values);
    }
}

using System;
using System.Collections;
using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>
    /// What a pulse takes from the strength of a fog in each tenth of a second: evenly more up to the middle, and then
    /// less again. It is reckoned when it is asked for, as a map can write a pulse of any length.
    /// </summary>
    internal sealed class FogPulse : IReadOnlyList<float>
    {
        private readonly float step;

        /// <param name="step">By how much two that follow each other differ.</param>
        public FogPulse(int count, float step)
        {
            Count = count;
            this.step = step;
        }

        public int Count { get; }

        public float this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return Math.Min(index, Count - 1 - index) * step;
            }
        }

        public IEnumerator<float> GetEnumerator()
        {
            for (int index = 0; index < Count; index++)
            {
                yield return this[index];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

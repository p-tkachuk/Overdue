using System.Collections.Generic;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Shares out a row of places that has no end: each who asks gets some that lie beside each other, and what is
    /// given back is shared out again.
    /// </summary>
    internal sealed class FreeRoom
    {
        // What is free before the end of all that was ever taken, in order, and no two of them touch.
        private readonly List<(int From, int End)> gaps = new List<(int From, int End)>();

        /// <summary>One above the highest place that was ever taken.</summary>
        public int Size { get; private set; }

        /// <returns>The first of the places.</returns>
        public int Take(int count)
        {
            for (int index = 0; index < gaps.Count; index++)
            {
                (int from, int end) = gaps[index];
                if (end - from >= count)
                {
                    SetGap(index, from + count, end);
                    return from;
                }
            }

            int first = Size;
            if (gaps.Count > 0 && gaps[^1].End == Size)
            {
                first = gaps[^1].From;
                gaps.RemoveAt(gaps.Count - 1);
            }

            Size = first + count;
            return first;
        }

        public void GiveBack(int first, int count)
        {
            if (count == 0)
            {
                return;
            }

            int next = 0;
            while (next < gaps.Count && gaps[next].From < first)
            {
                next++;
            }

            int end = first + count;
            if (next < gaps.Count && gaps[next].From == end)
            {
                end = gaps[next].End;
                gaps.RemoveAt(next);
            }

            if (next > 0 && gaps[next - 1].End == first)
            {
                gaps[next - 1] = (gaps[next - 1].From, end);
            }
            else
            {
                gaps.Insert(next, (first, end));
            }
        }

        private void SetGap(int index, int from, int end)
        {
            if (from == end)
            {
                gaps.RemoveAt(index);
            }
            else
            {
                gaps[index] = (from, end);
            }
        }
    }
}

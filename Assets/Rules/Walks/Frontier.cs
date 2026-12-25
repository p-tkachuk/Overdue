using System.Collections.Generic;

namespace Overdue.Walks
{
    /// <summary>What a search still has to look at, the cheapest first.</summary>
    internal sealed class Frontier
    {
        // Each stands before the two whose numbers are twice its own, and one more than that. The first has the
        // number 1.
        private readonly List<(int Cost, int What)> heap = new List<(int, int)> { default };

        public bool IsEmpty => heap.Count == 1;

        public void Add(int cost, int what)
        {
            heap.Add((cost, what));
            int at = heap.Count - 1;
            for (; at > 1 && heap[at / 2].Cost > cost; at /= 2)
            {
                heap[at] = heap[at / 2];
            }

            heap[at] = (cost, what);
        }

        public (int Cost, int What) Take()
        {
            (int Cost, int What) first = heap[1];
            (int Cost, int What) last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (IsEmpty)
            {
                return first;
            }

            int at = 1;
            for (int next = 2; next < heap.Count; next = at * 2)
            {
                if (next + 1 < heap.Count && heap[next + 1].Cost < heap[next].Cost)
                {
                    next++;
                }

                if (heap[next].Cost >= last.Cost)
                {
                    break;
                }

                heap[at] = heap[next];
                at = next;
            }

            heap[at] = last;
            return first;
        }
    }
}

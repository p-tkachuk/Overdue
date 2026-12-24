using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Shops
{
    /// <summary>
    /// Goes through something with parts that have parts themselves: each with all below it before the next one beside
    /// it. However deep it goes, it does not run out of stack.
    /// </summary>
    internal static class Walk
    {
        /// <param name="visit">
        /// Called for each one, and returns its parts in their order. They are asked for at once. Where it returns none
        /// for what it has seen before, a circle ends.
        /// </param>
        public static void Down<T>(T first, Func<T, IEnumerable<T>> visit)
        {
            var ahead = new Stack<T>();
            ahead.Push(first);
            while (ahead.Count > 0)
            {
                foreach (T part in visit(ahead.Pop()).Reverse())
                {
                    ahead.Push(part);
                }
            }
        }
    }
}

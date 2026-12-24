using System;
using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    /// <summary>A node of a path, with the ticks at which the stretch that leads to it begins and ends.</summary>
    internal readonly struct Stretch<T>
    {
        public Stretch(int begin, int end, T node)
        {
            Begin = begin;
            End = end;
            Node = node;
        }

        public int Begin { get; }

        /// <summary>When the node is reached.</summary>
        public int End { get; }

        public T Node { get; }
    }

    /// <summary>The nodes of a path in order, and when each is reached.</summary>
    internal sealed class Timeline<T>
    {
        /// <summary>A path the script does not have.</summary>
        public static readonly Timeline<T> NONE = new Timeline<T>(0);

        private readonly int offset;
        private readonly List<Stretch<T>> stretches = new List<Stretch<T>>();

        public Timeline(int offset)
        {
            this.offset = offset;
        }

        public int Count => stretches.Count;

        /// <summary>The tick of the last node; 0 without nodes.</summary>
        public int LastTick => Count == 0 ? 0 : stretches[Count - 1].End;

        /// <summary>Whether the path begins with a node that is taken as soon as the script starts.</summary>
        public bool HasNodeAtOnce => Count > 0 && IsReachedAtStart(stretches[0]);

        public Stretch<T> this[int index] => stretches[index];

        /// <summary>Adds a node, a number of ticks after the one before it.</summary>
        public void Add(int ticks, T node)
        {
            // Nodes without a time at the beginning are reached at the start, and the offset comes after them.
            bool isAtBeginning = Count == 0 || IsReachedAtStart(stretches[Count - 1]);
            if (isAtBeginning && ticks == 0)
            {
                stretches.Add(new Stretch<T>(0, 0, node));
                return;
            }

            int begin = isAtBeginning ? offset : LastTick;
            stretches.Add(new Stretch<T>(begin, begin + ticks, node));
        }

        /// <summary>The index of the first node not reached at a tick, looked for from an index on.</summary>
        public int FirstAhead(int from, int tick)
        {
            int index = from;
            while (index < Count && stretches[index].End <= tick)
            {
                index++;
            }

            return index;
        }

        /// <summary>The same path at the same times with other nodes.</summary>
        public Timeline<T> With(Func<T, T> change)
        {
            var changed = new Timeline<T>(offset);
            foreach (Stretch<T> stretch in stretches)
            {
                changed.stretches.Add(new Stretch<T>(stretch.Begin, stretch.End, change(stretch.Node)));
            }

            return changed;
        }

        private static bool IsReachedAtStart(Stretch<T> stretch) => stretch.Begin == 0 && stretch.End == 0;
    }
}

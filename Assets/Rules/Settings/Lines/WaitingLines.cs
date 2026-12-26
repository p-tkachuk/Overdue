using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>Texts whose lines wait to be carried out. A text ends a line, whatever follows it.</summary>
    internal sealed class WaitingLines
    {
        // Those that were begun or were put before the others, the next one on top.
        private readonly Stack<Rest> begun = new Stack<Rest>();

        private readonly Queue<Rest> behind = new Queue<Rest>();

        /// <summary>Puts a text behind all that waits.</summary>
        /// <param name="key">The key that sends it, for its first line.</param>
        public void AddBehind(string text, int key = Line.NO_KEY) => behind.Enqueue(new Rest(text, 0, key));

        /// <summary>
        /// Puts a text before all that waits, also before what is left of the one that is being read.
        /// </summary>
        public void AddBefore(string text) => begun.Push(new Rest(text, 0, Line.NO_KEY));

        /// <summary>Takes the next line that has any words.</summary>
        /// <returns>Whether there was one.</returns>
        public bool TryTake(out Line line)
        {
            line = null;
            if (begun.Count == 0 && behind.Count == 0)
            {
                return false;
            }

            var words = new List<string>();
            while (words.Count == 0 && (begun.Count > 0 || behind.Count > 0))
            {
                Rest rest = begun.Count > 0 ? begun.Pop() : behind.Dequeue();
                int next = LineReader.Read(rest.Text, rest.Start, words, out Range behindName);
                if (next < rest.Text.Length)
                {
                    begun.Push(new Rest(rest.Text, next, Line.NO_KEY));
                }

                line = new Line(words, rest.Text, behindName, rest.Key);
            }

            return words.Count > 0;
        }

        // What is left of a text.
        private readonly struct Rest
        {
            public Rest(string text, int start, int key)
            {
                Text = text;
                Start = start;
                Key = key;
            }

            public string Text { get; }

            public int Start { get; }

            public int Key { get; }
        }
    }
}

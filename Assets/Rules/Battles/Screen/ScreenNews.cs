using System.Collections.Generic;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// The news of a battle one after the other: each passes in a second, and the last one stands until another comes.
    /// </summary>
    internal sealed class ScreenNews
    {
        private const int MOST_LETTERS = 254;
        private const double SECONDS_TO_PASS = 1.0;

        private readonly Clock clock;
        private readonly Queue<string> waiting = new Queue<string>();

        // The first that waits, once it was looked at; null for none. Who comes with the same text is not needed.
        private string next;
        private double began;

        public ScreenNews(Clock clock) => this.clock = clock;

        /// <summary>The text that passes; null for none. It does until the frame in which its second is over.</summary>
        public string Passing { get; private set; }

        /// <summary>The text that stands, as no other one is behind it; null for none.</summary>
        public string Standing => Passing == null && waiting.Count == 1 ? waiting.Peek() : null;

        /// <summary>Whether the second of what passes is over by now, be there a frame or not.</summary>
        public bool IsPassingOver => clock.RealNow - began >= SECONDS_TO_PASS;

        /// <summary>Nothing waits any more. What passes goes on.</summary>
        public void Drop()
        {
            waiting.Clear();
            next = null;
        }

        /// <param name="news">What has come. It is taken out.</param>
        /// <param name="isHeld">Whether something else has the line, so that none begins to pass.</param>
        public void Frame(Queue<string> news, bool isHeld)
        {
            while (news.Count > 0)
            {
                Take(news.Dequeue());
            }

            if (Passing != null && IsPassingOver)
            {
                Passing = null;
            }

            if (!isHeld && Passing == null && waiting.Count > 0)
            {
                GoOn();
            }
        }

        private void Take(string text)
        {
            string cut = text.Length > MOST_LETTERS ? text.Substring(0, MOST_LETTERS) : text;
            if (cut == next)
            {
                return;
            }

            if (waiting.Count == 0)
            {
                next = cut;
            }

            waiting.Enqueue(cut);
        }

        private void GoOn()
        {
            next = waiting.Peek();
            if (waiting.Count > 1)
            {
                Passing = waiting.Dequeue();
                began = clock.RealNow;
                next = null;
            }
        }
    }
}

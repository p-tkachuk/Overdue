using System;
using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    /// <summary>The text of a command node, and whose it is.</summary>
    internal readonly struct Order
    {
        public Order(int actor, string text)
        {
            Actor = actor;
            Text = text;
        }

        public int Actor { get; }

        public string Text { get; }
    }

    /// <summary>A path of commands while it is played.</summary>
    internal sealed class OrderRun
    {
        private const string COMMENT = "#";

        private readonly Timeline<string> path;
        private readonly int actor;

        /// <summary>The index of the node to come.</summary>
        private int next;

        public OrderRun(Timeline<string> path, int actor)
        {
            this.path = path;
            this.actor = actor;
        }

        public void Begin()
        {
            next = 0;
        }

        /// <summary>Goes on to a tick and adds what is reached.</summary>
        public void MoveTo(int tick, List<Order> reached)
        {
            for (int end = path.FirstAhead(next, tick); next < end; next++)
            {
                string text = path[next].Node;
                if (!text.StartsWith(COMMENT, StringComparison.Ordinal))
                {
                    reached.Add(new Order(actor, text));
                }
            }
        }
    }
}

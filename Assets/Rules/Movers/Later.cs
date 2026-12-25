using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Keeps uses that wait. Each is an entity of the level, so that a save has it.</summary>
    internal sealed class Later
    {
        // Things with a delay can name each other so that more and more uses would wait. No level comes near so many.
        private const int MOST = 1000;

        private readonly Surroundings around;
        private int count;

        public Later(Surroundings around) => this.around = around;

        /// <summary>Has something used after a while.</summary>
        /// <param name="target">The name of those that are used then; empty for none.</param>
        /// <param name="message">Empty for none.</param>
        /// <param name="isShown">Whether the message is for the leader, who has set this off.</param>
        public void Add(string target, string message, bool isShown, long ticks)
        {
            if (count >= MOST)
            {
                return;
            }

            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [Workshop.CLASS] = WaitingUse.CLASS,
            };
            AddWord(words, Effect.TARGET, target);
            AddWord(words, Effect.MESSAGE, message);
            Entity entity = around.Level.Add(words);
            entity.Stops = Stops.Nothing;
            entity.Mover = new Motion { Due = around.Now + ticks, IsOn = isShown };
            var waiting = new WaitingUse(entity, around);
            around.Roster.Add(waiting);
            waiting.Enter();
        }

        /// <summary>One more waits, new or from a save.</summary>
        public void Begin() => count++;

        /// <summary>One is due, and leaves the level.</summary>
        public void End(WaitingUse waiting)
        {
            count--;
            around.Roster.Remove(waiting);
            around.Level.Remove(waiting.Entity);
        }

        private static void AddWord(Dictionary<string, string> words, string key, string text)
        {
            if (text.Length > 0)
            {
                words.Add(key, text);
            }
        }
    }
}

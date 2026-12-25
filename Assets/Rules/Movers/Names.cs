using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Uses things by their names, and opens passages.</summary>
    internal sealed class Names
    {
        /// <summary>The key of a thing's name.</summary>
        public const string NAME = "targetname";

        // Doors can name each other so that they would set each other off for ever. No level comes near so many.
        private const int MOST_OPENINGS = 1000;

        private readonly Level level;
        private readonly List<(string Name, Thing Thing)> named = new List<(string, Thing)>();

        // How often a team has opened by a single use from outside, and how many of the uses that came of it still run.
        private int openings;
        private int depth;

        public Names(Level level) => this.level = level;

        /// <summary>Takes in a thing. They come in the order of their numbers.</summary>
        public void Add(Thing thing)
        {
            string name = Wording.TextOf(thing.Entity, NAME);
            if (name.Length > 0)
            {
                named.Add((name, thing));
            }
        }

        /// <summary>Uses all that have a name, each thing or team once.</summary>
        public void Use(string name)
        {
            depth++;
            foreach (Thing thing in Find(name, null))
            {
                thing.Use();
            }

            EndUse();
        }

        /// <summary>A team is to open, and what its doors name is used by that.</summary>
        /// <returns>Whether it may. Then <see cref="EndUse"/> has to follow.</returns>
        public bool BeginOpening()
        {
            if (openings == MOST_OPENINGS)
            {
                return false;
            }

            openings++;
            depth++;
            return true;
        }

        /// <summary>A door that opens uses what it names, but not its own team.</summary>
        public void UseByDoor(string name, Team own)
        {
            foreach (Thing thing in Find(name, own))
            {
                thing.UseByDoor();
            }
        }

        /// <summary>Opens or shuts the passages of a name.</summary>
        public void SetPassages(string name, bool isOpen)
        {
            foreach ((string other, Thing thing) in named)
            {
                if (thing is Passage passage && Wording.IsSameName(name, other) && IsThere(thing))
                {
                    passage.Set(isOpen);
                }
            }
        }

        /// <summary>What came of a use is done.</summary>
        public void EndUse()
        {
            depth--;
            if (depth == 0)
            {
                openings = 0;
            }
        }

        // They are gathered first, as what one of them does can change the others.
        private List<Thing> Find(string name, Team except)
        {
            var found = new List<Thing>();
            var together = new HashSet<object>();
            foreach ((string other, Thing thing) in named)
            {
                if (Wording.IsSameName(name, other) && thing.Together != except && IsThere(thing)
                    && together.Add(thing.Together))
                {
                    found.Add(thing);
                }
            }

            return found;
        }

        private bool IsThere(Thing thing) => level.Find(thing.Entity.Number) == thing.Entity;
    }
}

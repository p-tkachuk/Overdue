using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Uses things by their names, and opens passages.</summary>
    internal sealed class Names
    {
        /// <summary>The key of a thing's name.</summary>
        public const string NAME = "targetname";

        // Things can name each other so that they would set each other off for ever. No level comes near so many uses.
        private const int MOST_USES = 1000;

        private readonly Level level;
        private readonly Dictionary<string, List<Thing>> named =
            new Dictionary<string, List<Thing>>(StringComparer.OrdinalIgnoreCase);

        // How many names were used by a single use from outside, and how many of these uses still run.
        private int uses;
        private int depth;

        // How many were used in a tick.
        private int usesInTick;
        private long tick;

        public Names(Level level) => this.level = level;

        /// <summary>
        /// Whether so much was set off in this tick already that what can wait has to. Only a level whose things name
        /// each other in circles comes to that.
        /// </summary>
        public bool AreBusy => tick == level.Ticks && usesInTick >= MOST_USES;

        /// <summary>Takes in a thing. They come in the order of their numbers.</summary>
        public void Add(Thing thing)
        {
            string name = Wording.TextOf(thing.Entity, NAME);
            if (name.Length == 0)
            {
                return;
            }

            if (!named.TryGetValue(name, out List<Thing> things))
            {
                things = new List<Thing>(1);
                named.Add(name, things);
            }

            things.Add(thing);
        }

        /// <summary>All that have a name, by their numbers, also those that are gone from the level.</summary>
        public IReadOnlyList<Thing> Find(string name) =>
            !string.IsNullOrEmpty(name) && named.TryGetValue(name, out List<Thing> things)
                ? things
                : (IReadOnlyList<Thing>)Array.Empty<Thing>();

        /// <summary>Uses all that have a name, each thing or team once.</summary>
        /// <param name="user">What names them; null for nobody.</param>
        public void Use(string name, Entity user) => UseAll(name, user, null);

        /// <summary>A door that opens uses what it names, but not its own team.</summary>
        public void UseByDoor(string name, Door door) => UseAll(name, door.Entity, door.Team);

        /// <summary>Opens or shuts the passages of a name.</summary>
        public void SetPassages(string name, bool isOpen)
        {
            foreach (Thing thing in Find(name))
            {
                if (thing is Passage passage && IsThere(thing))
                {
                    passage.Set(isOpen);
                }
            }
        }

        // What one of them does can lead back here, and can take others out of the level.
        private void UseAll(string name, Entity user, Team opening)
        {
            IReadOnlyList<Thing> things = Find(name);
            if (things.Count == 0 || uses == MOST_USES)
            {
                return;
            }

            Count();
            depth++;
            try
            {
                var used = new HashSet<object>();
                foreach (Thing thing in things)
                {
                    if (thing.Together == opening || !IsThere(thing) || !used.Add(thing.Together))
                    {
                        continue;
                    }

                    if (opening == null)
                    {
                        thing.Use(user);
                    }
                    else
                    {
                        thing.UseByDoor(user);
                    }
                }
            }
            finally
            {
                depth--;
                if (depth == 0)
                {
                    uses = 0;
                }
            }
        }

        private void Count()
        {
            uses++;
            if (tick != level.Ticks)
            {
                tick = level.Ticks;
                usesInTick = 0;
            }

            usesInTick++;
        }

        private bool IsThere(Thing thing) => level.Find(thing.Entity.Number) == thing.Entity;
    }
}

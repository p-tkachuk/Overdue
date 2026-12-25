using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Looks whether somebody is where a door shuts.</summary>
    internal sealed class Lookout
    {
        // The space goes so much farther to every side.
        private const float WIDER = 1;

        // With so many other bodies around it a door shuts whoever is there, such as a drum that turns within walls.
        private const int ENCLOSED = 3;

        private readonly Level level;
        private readonly People people;
        private readonly List<Entity> found = new List<Entity>();

        public Lookout(Level level, People people)
        {
            this.level = level;
            this.people = people;
        }

        /// <summary>Whether a door may shut.</summary>
        /// <param name="lowest">The corners of what it fills then, in the map.</param>
        public bool IsFree(Entity door, Vector3 lowest, Vector3 highest)
        {
            var wider = new Vector3(WIDER);
            people.Find(lowest - wider, highest + wider, found);
            if (found.Count == 0)
            {
                return true;
            }

            level.Space.FindTouched(lowest - wider, highest + wider, Stops.Body, found);
            found.Remove(door);
            return found.Count >= ENCLOSED;
        }
    }
}

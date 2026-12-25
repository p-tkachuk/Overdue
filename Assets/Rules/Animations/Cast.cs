using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Animations
{
    /// <summary>All who are in a level, in the order of their numbers.</summary>
    internal sealed class Cast
    {
        private readonly Level level;
        private readonly Repertoires repertoires;
        private readonly Choices choices;
        private readonly Ground ground;
        private readonly List<Actor> actors = new List<Actor>();

        public Cast(Level level, Repertoires repertoires, Choices choices)
        {
            this.level = level;
            this.repertoires = repertoires;
            this.choices = choices;
            ground = new Ground(level);
        }

        public int Count => actors.Count;

        public Actor this[int index] => actors[index];

        /// <summary>
        /// A frame is drawn: takes in who is new, lets go of who has left, and sees how all the others have moved.
        /// </summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Follow(float share)
        {
            IReadOnlyList<Entity> entities = level.Entities;
            int known = actors.Count;
            int next = 0;
            int kept = 0;
            for (int index = 0; index < entities.Count; index++)
            {
                Entity entity = entities[index];
                // Numbers only go up, so whoever is passed over here has left.
                while (next < known && actors[next].Entity.Number < entity.Number)
                {
                    next++;
                }

                if (next < known && actors[next].Entity == entity)
                {
                    actors[kept] = actors[next];
                    actors[kept].Track.Follow(entity, share);
                    next++;
                }
                else
                {
                    var actor = new Actor(entity, share, this, ground, repertoires, choices);
                    if (kept < actors.Count)
                    {
                        actors[kept] = actor;
                    }
                    else
                    {
                        actors.Add(actor);
                    }
                }

                kept++;
            }

            actors.RemoveRange(kept, actors.Count - kept);
        }

        /// <summary>Somebody who was there in the last frame; null for anybody else.</summary>
        public Actor Find(Entity entity)
        {
            int low = 0;
            int high = actors.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (actors[middle].Entity.Number < entity.Number)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low < actors.Count && actors[low].Entity == entity ? actors[low] : null;
        }

        /// <summary>How somebody has moved in this frame; null for one who is not there.</summary>
        public Track TrackOf(Entity entity) => Find(entity)?.Track;
    }
}

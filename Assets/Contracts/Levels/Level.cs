using System;
using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// The level being played: the only place that says how anything in the map stands now. Who moves or changes
    /// something writes it here; traces, saves, sounds and the picture read it here. Made by the part Levels, or by
    /// Saves from a save; held by Play, which drops it as the level is left.
    /// </summary>
    public sealed class Level
    {
        private readonly EntityList entities = new EntityList();
        private Entity leader;

        public Level(string mapName)
        {
            MapName = mapName;
        }

        public string MapName { get; }

        /// <summary>How many ticks have run since the level was made.</summary>
        public long Ticks { get; set; }

        /// <summary>
        /// All that is in the level, in the order of the numbers. It may be gone through while things are made and
        /// removed: a new one then comes last, and a removed one no more.
        /// </summary>
        public IReadOnlyList<Entity> Entities => entities;

        /// <summary>The one the player walks; null while there is none.</summary>
        /// <exception cref="ArgumentException">It is not in this level.</exception>
        public Entity Leader
        {
            get => leader;
            set
            {
                if (value != null && Find(value.Number) != value)
                {
                    throw new ArgumentException($"Entity {value.Number} is not in this level.", nameof(value));
                }

                leader = value;
            }
        }

        /// <summary>The music that plays; null for none.</summary>
        public string Music { get; set; }

        /// <summary>The entity with a number; null for none.</summary>
        public Entity Find(int number) => entities.Find(number);

        /// <summary>Takes in something made while the level runs, and gives it the next number.</summary>
        public Entity Add(IReadOnlyDictionary<string, string> words) => Add(entities.NextNumber, words);

        /// <summary>
        /// Takes in something that has its number already, as whoever makes the level does. The numbers go up from one
        /// to the next, and some may be left out.
        /// </summary>
        /// <exception cref="ArgumentException">The number is not above all that were given before.</exception>
        public Entity Add(int number, IReadOnlyDictionary<string, string> words)
        {
            var entity = new Entity(this, number, words);
            entities.Add(entity);
            return entity;
        }

        public void Remove(Entity entity)
        {
            entities.Remove(entity);
            if (entity == leader)
            {
                leader = null;
            }
        }
    }
}

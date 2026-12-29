using System;
using System.Collections.Generic;
using Overdue.Collision;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>
    /// The level being played: the only place that says how anything in the map stands now. Who moves or changes
    /// something writes it here; traces, saves, sounds and the picture read it here. Made by the part Levels, or by
    /// Saves from a save; held by Play, which drops it as the level is left.
    /// </summary>
    public sealed class Level
    {
        private const int COMPANIONS = 2;

        private readonly EntityList entities = new EntityList();
        private Entity leader;

        public Level(IMap map)
        {
            Map = map;
        }

        /// <summary>The map's file as read. It never changes.</summary>
        public IMap Map { get; }

        /// <summary>How many ticks have run since the level was made.</summary>
        public long Ticks { get; set; }

        /// <summary>
        /// All that is in the level, in the order of the numbers. It may be gone through while things are made and
        /// removed: a new one then comes last, and a removed one no more.
        /// </summary>
        public IReadOnlyList<Entity> Entities => entities;

        /// <summary>How the map's lights stand.</summary>
        public Lights Lights { get; } = new Lights();

        /// <summary>
        /// The lamp of the world, which shines on those whose kind has it (<see cref="EntityKind.HasLamp"/>). Whoever
        /// puts another one here puts it into their <see cref="Look.Lighting"/> too.
        /// </summary>
        public Lamp Lamp { get; set; }

        /// <summary>The sky and the fog.</summary>
        public Weather Weather { get; set; }

        /// <summary>
        /// The numbers of the map's passages that are open. Doors that shut tight open and shut them, and what lies
        /// behind a shut one is not seen.
        /// </summary>
        public ISet<int> OpenPassages { get; } = new HashSet<int>();

        /// <summary>What there is to bump into in it; null until the level is entered.</summary>
        public ISpace Space { get; set; }

        /// <summary>
        /// The name of the corner to which the next call sends a train, when the call names none itself. Written by the
        /// console's line for it; null at first.
        /// </summary>
        public string CalledCorner { get; set; }

        /// <summary>
        /// The one the player walks; null while there is none. It is another one when another member of the party takes
        /// the lead, which the part Orders writes.
        /// </summary>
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

        /// <summary>
        /// The two others of the party who are in the level, in the order in which they joined
        /// (Party.At): always two places, null where nobody is. Written by the part Orders, and before it by Saves for
        /// those whom a save has in the level: Orders brings in the others of the party, as it enters the level.
        /// </summary>
        public IList<Entity> Companions { get; } = new Entity[COMPANIONS];

        /// <summary>
        /// The scripts that play beside the game, by the names they were asked for with, the newest first. Kept by the
        /// part Scenes; a level that is made with some, as from a save, begins with them.
        /// </summary>
        public IList<string> AmbientScenes { get; } = new List<string>();

        /// <summary>
        /// The name of the music that plays, also while it pauses; null for none. Written by the part Sounds. A level
        /// that is made with one, as from a save, begins with it from its beginning; one that has none when it is
        /// entered keeps what plays.
        /// </summary>
        public string Music { get; set; }

        /// <summary>
        /// Whether the player sees through the eyes of the leader, and not him from behind. Kept by the part Leading; a
        /// level that is made with it, as from a save, begins so.
        /// </summary>
        public bool IsSeenFromHisEyes { get; set; }

        /// <summary>The blocks of a save about the level that no part understands, written back as they were.</summary>
        public IList<byte[]> Unread { get; } = new List<byte[]>();

        /// <summary>The entity with a number; null for none.</summary>
        public Entity Find(int number) => entities.Find(number);

        /// <summary>Takes in something made while the level runs, and gives it the next number.</summary>
        /// <param name="kind">Null for one that the game's table does not have.</param>
        public Entity Add(IReadOnlyDictionary<string, string> words, EntityKind kind = null) =>
            Add(entities.NextNumber, words, kind);

        /// <summary>
        /// Takes in something that has its number already, as whoever makes the level does. The numbers go up from one
        /// to the next, and some may be left out.
        /// </summary>
        /// <exception cref="ArgumentException">The number is not above all that were given before.</exception>
        public Entity Add(int number, IReadOnlyDictionary<string, string> words, EntityKind kind = null)
        {
            var entity = new Entity(this, number, words, kind);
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

            for (int place = 0; place < Companions.Count; place++)
            {
                if (Companions[place] == entity)
                {
                    Companions[place] = null;
                }
            }
        }
    }
}

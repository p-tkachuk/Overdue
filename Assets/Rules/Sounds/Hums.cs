using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>What everybody in the level hums, as the record says it anew in every frame.</summary>
    internal sealed class Hums
    {
        private readonly Dictionary<Entity, Hum> hums = new Dictionary<Entity, Hum>();
        private readonly List<Entity> ended = new List<Entity>();
        private readonly ActiveSounds sounds;

        public Hums(ActiveSounds sounds)
        {
            this.sounds = sounds;
        }

        public void Leave() => hums.Clear();

        /// <param name="canBegin">Whether new ones begin; those that are no more in the record end in any case.</param>
        public void Frame(Level level, bool canBegin)
        {
            foreach (KeyValuePair<Entity, Hum> pair in hums)
            {
                Entity entity = pair.Key;
                if (!string.Equals(entity.Hum, pair.Value.Name, StringComparison.OrdinalIgnoreCase)
                    || level.Find(entity.Number) != entity)
                {
                    pair.Value.Sound?.End();
                    ended.Add(entity);
                }
            }

            foreach (Entity entity in ended)
            {
                hums.Remove(entity);
            }

            ended.Clear();

            // By their places, as going through them otherwise leaves something behind in every frame.
            IReadOnlyList<Entity> entities = level.Entities;
            for (int index = 0; canBegin && index < entities.Count; index++)
            {
                Entity entity = entities[index];
                if (!string.IsNullOrEmpty(entity.Hum) && !hums.ContainsKey(entity))
                {
                    hums.Add(entity, new Hum(entity.Hum, sounds.BeginHum(entity)));
                }
            }
        }

        private readonly struct Hum
        {
            public Hum(string name, ActiveSound sound)
            {
                Name = name;
                Sound = sound;
            }

            public string Name { get; }

            /// <summary>Null when there is no sound of that name.</summary>
            public ActiveSound Sound { get; }
        }
    }
}

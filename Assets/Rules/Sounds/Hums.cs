using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Sounds
{
    /// <summary>
    /// What everybody in the level hums, as the record says it anew in every frame. What moves by itself does not hum
    /// while it is heard with its setting out or its arriving: the hum waits behind that. Of such a hum the game tells
    /// only once. So one that nobody could hear on all of its way is still to come when the way is over, and is heard
    /// when its source is shut off no longer, until that sets out again or is shut off. For the player who has chosen
    /// that it is over with the way (<see cref="Choices.MendsMissingSounds"/>).
    /// </summary>
    internal sealed class Hums
    {
        private readonly Dictionary<Entity, Hum> hums = new Dictionary<Entity, Hum>();

        // Those of a way that is over which nobody could hear yet.
        private readonly Dictionary<Entity, ActiveSound> late = new Dictionary<Entity, ActiveSound>();
        private readonly List<Entity> ended = new List<Entity>();
        private readonly ActiveSounds sounds;
        private readonly Choices choices;

        public Hums(ActiveSounds sounds, Choices choices)
        {
            this.sounds = sounds;
            this.choices = choices;
        }

        public void Leave()
        {
            hums.Clear();
            late.Clear();
        }

        /// <param name="canBegin">Whether new ones begin; those that are no more in the record end in any case.</param>
        public void Frame(Level level, bool canBegin)
        {
            foreach (KeyValuePair<Entity, Hum> pair in hums)
            {
                Entity entity = pair.Key;
                Hum hum = pair.Value;
                bool isThere = level.Find(entity.Number) == entity;
                bool isHeardOfItself = hum.IsOfWay && sounds.IsHeardOfItself(entity);
                if (hum.Sound != null)
                {
                    hum.Sound.IsHeldBack = isHeardOfItself;
                }

                if (isThere && string.Equals(entity.Hum, hum.Name, StringComparison.OrdinalIgnoreCase))
                {
                    // One that has begun gives way to what its source is heard with next, and begins again after it. So
                    // does one that was over since its source was shut off, as this sets out anew.
                    if (isHeardOfItself && hum.Sound != null && (hum.Sound.IsOver || !hum.Sound.IsNew))
                    {
                        hum.Sound.End();
                        ended.Add(entity);
                    }

                    continue;
                }

                ended.Add(entity);
                if (isThere && hum.IsOfWay && hum.Sound?.IsOver == false && !hum.Sound.HasComeThrough
                    && !choices.MendsMissingSounds)
                {
                    late[entity] = hum.Sound;
                }
                else
                {
                    hum.Sound?.End();
                }
            }

            Forget(hums);
            foreach (KeyValuePair<Entity, ActiveSound> pair in late)
            {
                Entity entity = pair.Key;
                pair.Value.IsHeldBack = sounds.IsHeardOfItself(entity);
                if (pair.Value.IsOver || !string.IsNullOrEmpty(entity.Hum))
                {
                    pair.Value.End();
                    ended.Add(entity);
                }
            }

            Forget(late);

            // By their places, as going through them otherwise leaves something behind in every frame.
            IReadOnlyList<Entity> entities = level.Entities;
            for (int index = 0; canBegin && index < entities.Count; index++)
            {
                Entity entity = entities[index];
                if (string.IsNullOrEmpty(entity.Hum) || hums.ContainsKey(entity))
                {
                    continue;
                }

                bool isOfWay = SoundWords.HumsOnItsWay(entity);
                ActiveSound sound = sounds.BeginHum(entity, isOfWay);
                if (sound != null)
                {
                    sound.IsHeldBack = isOfWay && sounds.IsHeardOfItself(entity);
                }

                hums.Add(entity, new Hum(entity.Hum, sound, isOfWay));
            }
        }

        private void Forget<T>(Dictionary<Entity, T> among)
        {
            foreach (Entity entity in ended)
            {
                among.Remove(entity);
            }

            ended.Clear();
        }

        private readonly struct Hum
        {
            public Hum(string name, ActiveSound sound, bool isOfWay)
            {
                Name = name;
                Sound = sound;
                IsOfWay = isOfWay;
            }

            public string Name { get; }

            /// <summary>Null when there is no sound of that name.</summary>
            public ActiveSound Sound { get; }

            /// <summary>Whether something that moves by itself hums it on its way.</summary>
            public bool IsOfWay { get; }
        }
    }
}

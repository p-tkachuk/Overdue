using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>All sounds that have begun and not ended, in the order in which they began.</summary>
    internal sealed class ActiveSounds
    {
        private readonly List<ActiveSound> sounds = new List<ActiveSound>();
        private readonly Walls walls = new Walls();
        private readonly IKept<Sound> store;
        private readonly Volumes volumes;
        private readonly ShutOff shutOff;

        private Slide dim = Slide.At(1f);
        private bool isGameHalted;
        private int lastNumber;

        public ActiveSounds(IKept<Sound> store, Volumes volumes, ShutOff shutOff)
        {
            this.store = store;
            this.volumes = volumes;
            this.shutOff = shutOff;
        }

        /// <summary>
        /// Begins a sound. On a channel of somebody, and when something that moves by itself or a speaker asks, it
        /// takes the place of the one before. Of what belongs to somebody only the last is heard that was asked for
        /// before a frame, on whatever channel, and so too when he is shut off no longer. One without a name is silent,
        /// but takes the place of others as well.
        /// </summary>
        /// <returns>
        /// The sound, which can be the one before that goes on; null when there is none of that name.
        /// </returns>
        public ActiveSound Begin(in SoundCue cue)
        {
            ActiveSound before = FindBefore(cue);
            Sound sound = Get(cue.Name);
            if (before != null && sound != null && before.GoesOnWith(cue))
            {
                before.Tune(cue);
                MakeLast(cue, before);
                return before;
            }

            before?.End();
            ActiveSound begun = sound != null ? Add(new ActiveSound(++lastNumber, cue, sound)) : null;
            if (begun != null || string.IsNullOrEmpty(cue.Name))
            {
                MakeLast(cue, begun);
            }

            return begun;
        }

        /// <summary>Begins what somebody is heard with all the time; null when there is no such sound.</summary>
        /// <param name="isOfWay">Whether it is what something that moves by itself hums on its way.</param>
        public ActiveSound BeginHum(Entity entity, bool isOfWay)
        {
            var cue = new SoundCue(entity.Hum, entity, isLooped: true);
            Sound sound = Get(cue.Name);
            return sound == null ? null : Add(new ActiveSound(0, cue, sound, isOfWay));
        }

        /// <summary>
        /// Whether something that moves by itself is still heard with what it asked for last, such as its setting out.
        /// </summary>
        public bool IsHeardOfItself(Entity entity)
        {
            foreach (ActiveSound sound in sounds)
            {
                if (sound.Cue.Source == entity && !sound.IsHum && !sound.IsOver && IsOfItself(sound.Cue))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The first that was asked for, that has not ended and that fits; null for none.</summary>
        public ActiveSound Find(Predicate<ActiveSound> fits) =>
            sounds.Find(sound => !sound.IsHum && !sound.IsOver && fits(sound));

        /// <summary>Ends all that were asked for and that fit.</summary>
        public void End(Predicate<ActiveSound> fits, float seconds = 0f)
        {
            foreach (ActiveSound sound in sounds)
            {
                if (!sound.IsHum && !sound.IsOver && fits(sound))
                {
                    sound.End(seconds);
                }
            }
        }

        /// <summary>Drops all but the music, as the level is left.</summary>
        public void Leave() => sounds.RemoveAll(sound => !sound.IsMusic);

        public void Dim(float share, float seconds) => dim = new Slide(dim.Value, Shares.Of(share), seconds);

        /// <summary>
        /// Notes who stands still from now on: what had been heard before the game was halted, but not the music.
        /// </summary>
        public void Take(Halt halt)
        {
            bool isFirst = halt == Halt.Game && !isGameHalted;
            isGameHalted = halt == Halt.Game || isGameHalted && halt != Halt.Nothing;
            if (isFirst || halt == Halt.Nothing)
            {
                foreach (ActiveSound sound in sounds)
                {
                    sound.IsOfHaltedGame = isFirst && !sound.IsNew && !sound.IsMusic;
                }
            }
        }

        /// <summary>Goes on with all, and writes those that are not over.</summary>
        /// <param name="ear">
        /// Null while nobody has looked at the level yet. Then only that goes on which is heard everywhere.
        /// </param>
        /// <param name="level">Null while there is none.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Frame(Vector3? ear, Level level, float share, float seconds, Halt halt, List<HeardSound> heard)
        {
            heard.Clear();
            if (ear is Vector3 place)
            {
                walls.Frame(place, level?.Space, seconds);
            }

            if (halt == Halt.Nothing)
            {
                dim.GoOn(Math.Min(seconds, ActiveSound.LONGEST_STEP));
            }

            int left = 0;
            foreach (ActiveSound sound in sounds)
            {
                if (ear == null && !sound.IsNowhere)
                {
                    left += sound.IsOver ? 0 : 1;
                    continue;
                }

                bool isStill = halt == Halt.All || halt == Halt.Game && sound.IsOfHaltedGame;
                if (!sound.IsOver)
                {
                    sound.Follow(level, share);
                }

                if (!sound.IsOver)
                {
                    sound.Ask(shutOff, ear ?? Vector3.Zero);
                }

                if (!sound.IsOver && sound.IsPlayed)
                {
                    sound.GoOn(seconds, isStill);
                }
                else if (!sound.IsOver && !isStill)
                {
                    sound.PassUnplayed(seconds);
                }

                if (!sound.IsOver)
                {
                    if (sound.IsPlayed)
                    {
                        heard.Add(sound.Hear(walls, volumes, dim.Value, isStill));
                    }

                    left++;
                }
            }

            if (left < sounds.Count)
            {
                sounds.RemoveAll(sound => sound.IsOver);
            }
        }

        // The one that a new sound takes the place of; null for none.
        private ActiveSound FindBefore(in SoundCue cue)
        {
            Entity source = cue.Source;
            int channel = cue.Channel;
            if (source == null)
            {
                return null;
            }

            if (channel > 0)
            {
                return Find(sound => sound.Cue.Source == source && sound.Cue.Channel == channel);
            }

            return IsOfItself(cue) ? Find(sound => sound.Cue.Source == source && IsOfItself(sound.Cue)) : null;
        }

        // The game keeps one sound of each source to tell of, the one that was asked for last. Of the others those are
        // lost at once that wait to be heard, and the rest when the source is shut off.
        private void MakeLast(in SoundCue cue, ActiveSound last)
        {
            if (!ActiveSound.BelongsToSource(cue))
            {
                return;
            }

            foreach (ActiveSound sound in sounds)
            {
                if (sound.IsHum || !sound.IsOfSource || sound.Cue.Source != cue.Source)
                {
                    continue;
                }

                sound.IsFollowed = sound != last;
                if (sound.IsFollowed && sound.IsUnheard)
                {
                    sound.End();
                }
            }
        }

        // Whether something that moves by itself, or a speaker, has asked: with only a name and itself.
        private static bool IsOfItself(in SoundCue cue) =>
            cue.Volume == null && cue.Attenuation == null && cue.Channel == 0 && !cue.IsLooped;

        private ActiveSound Add(ActiveSound sound)
        {
            sounds.Add(sound);
            return sound;
        }

        private Sound Get(string name) => string.IsNullOrEmpty(name) ? null : store.Get(name);
    }
}

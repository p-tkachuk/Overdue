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

        private Slide dim = Slide.At(1f);
        private bool isGameHalted;
        private int lastNumber;

        public ActiveSounds(IKept<Sound> store, Volumes volumes)
        {
            this.store = store;
            this.volumes = volumes;
        }

        /// <summary>
        /// Begins a sound. On a channel of somebody, and when something that moves by itself asks, it takes the place
        /// of the one before.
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
                return before;
            }

            before?.End();
            return sound == null ? null : Add(new ActiveSound(++lastNumber, cue, sound));
        }

        /// <summary>Begins what somebody is heard with all the time; null when there is no such sound.</summary>
        public ActiveSound BeginHum(Entity entity)
        {
            var cue = new SoundCue(
                entity.Hum, entity, SoundWords.VolumeOf(entity), SoundWords.AttenuationOf(entity), isLooped: true);
            Sound sound = Get(cue.Name);
            return sound == null ? null : Add(new ActiveSound(0, cue, sound));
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
        /// <param name="level">Null while there is none.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Frame(Vector3 ear, Level level, float share, float seconds, Halt halt, List<HeardSound> heard)
        {
            heard.Clear();
            walls.Frame(ear, level?.Space, seconds);
            if (halt == Halt.Nothing)
            {
                dim.GoOn(Math.Min(seconds, ActiveSound.LONGEST_STEP));
            }

            int left = 0;
            foreach (ActiveSound sound in sounds)
            {
                bool isStill = halt == Halt.All || halt == Halt.Game && sound.IsOfHaltedGame;
                if (!sound.IsOver)
                {
                    sound.GoOn(seconds, isStill);
                    sound.Follow(level, share);
                }

                if (!sound.IsOver)
                {
                    heard.Add(sound.Hear(walls, volumes, dim.Value, isStill));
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

            return IsOfItself(cue) && !SoundWords.IsSpeaker(source)
                ? Find(sound => sound.Cue.Source == source && IsOfItself(sound.Cue))
                : null;
        }

        // Whether something that moves by itself has asked: with only a name and itself.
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

using System;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>
    /// A place for one track of music. It moves the track between nothing and its volume; one that goes away for good
    /// is left to <see cref="ISounds"/>, so that a new one can come meanwhile.
    /// </summary>
    public sealed class MusicPlace : IMusic
    {
        // The whole way between nothing and the volume of a track.
        private const float SECONDS_TO_COME = 2f;

        private const float LONGEST_FRAME = 0.1f;

        private readonly ISounds sounds;
        private readonly Clock clock;

        private Level level;

        // The sound of the track, and its name as it was asked for; 0 and null without one.
        private int number;
        private string track;
        private float volume;

        // How much of its volume it has, from 0 to 1.
        private float share;
        private bool isPaused;

        // Whether it waits with nothing left of it.
        private bool isStill;

        public MusicPlace(ISounds sounds, Clock clock)
        {
            this.sounds = sounds;
            this.clock = clock;
        }

        /// <inheritdoc/>
        public void Enter(Level level)
        {
            this.level = level;
            if (level == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(level.Music))
            {
                Play(level.Music);
                return;
            }

            ForgetIfOver();
            level.Music = track;
        }

        /// <inheritdoc/>
        public void Leave() => level = null;

        /// <inheritdoc/>
        public void Play(string name, float volume = 1f, bool isLooped = true)
        {
            if (number != 0)
            {
                sounds.End(number, share * SECONDS_TO_COME);
                Forget();
            }

            bool hasName = !string.IsNullOrEmpty(name);
            if (level != null)
            {
                level.Music = hasName ? name : null;
            }

            if (!hasName)
            {
                return;
            }

            number = sounds.Play(SoundCue.Everywhere(name, 0f, isLooped, SoundKind.Music));
            if (number != 0)
            {
                track = name;
                this.volume = volume > 0f ? volume : 0f;
            }
        }

        /// <inheritdoc/>
        public void End() => Play(string.Empty);

        /// <inheritdoc/>
        public void Pause()
        {
            if (number == 0)
            {
                return;
            }

            isPaused = true;
            StandStillAtNothing();
        }

        /// <inheritdoc/>
        public void Resume()
        {
            isPaused = false;
            if (isStill)
            {
                isStill = false;
                sounds.Bend(number, 1f, 1f, 0f);
            }
        }

        /// <inheritdoc/>
        public void Frame(Halt halt)
        {
            ForgetIfOver();
            float goal = isPaused ? 0f : 1f;
            if (halt == Halt.All || number == 0 || share == goal)
            {
                return;
            }

            float way = Math.Min(clock.RealSeconds, LONGEST_FRAME) / SECONDS_TO_COME;
            share = isPaused ? Math.Max(share - way, 0f) : Math.Min(share + way, 1f);
            sounds.Fade(number, share * volume, share * volume, 0f);
            StandStillAtNothing();
        }

        private void StandStillAtNothing()
        {
            if (isPaused && !isStill && share <= 0f)
            {
                isStill = true;
                sounds.Bend(number, 0f, 0f, 0f);
            }
        }

        // One that is not looped ends by itself, and any can be ended by its name.
        private void ForgetIfOver()
        {
            if (number != 0 && !sounds.IsHeard(number))
            {
                Forget();
            }
        }

        private void Forget()
        {
            number = 0;
            track = null;
            share = 0f;
            isPaused = false;
            isStill = false;
        }
    }
}

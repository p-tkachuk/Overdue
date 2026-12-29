using System;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>
    /// A place for one track of music. It moves the track between nothing and its volume; one that goes away for good
    /// is left to <see cref="ISounds"/>, so that a new one can come meanwhile. A track whose file has not been read
    /// begins when it has, some frames later: these are the largest of all sounds, and no frame waits for one.
    /// </summary>
    public sealed class MusicPlace : IMusic
    {
        // The whole way between nothing and the volume of a track, when nobody says otherwise.
        private const float USUAL_SECONDS = 2f;

        private const float LONGEST_FRAME = 0.1f;

        private readonly ISounds sounds;
        private readonly Clock clock;
        private readonly float secondsToCome;
        private readonly float secondsToGo;

        private Level level;

        // The sound of the track, and its name as it was asked for; 0 and null without one. A track that is still being
        // read has a name and no sound.
        private int number;
        private string track;
        private float volume;
        private bool isLooped;
        private bool isBeingRead;

        // How much of its volume it has, from 0 to 1.
        private float share;
        // Whether it waits with nothing left of it.
        private bool isStill;

        /// <param name="secondsToCome">
        /// How long the whole way from nothing to the volume of a track takes. With 0 it has its volume at once.
        /// </param>
        /// <param name="secondsToGo">The same for the way to nothing. Above 0.</param>
        public MusicPlace(
            ISounds sounds, Clock clock, float secondsToCome = USUAL_SECONDS, float secondsToGo = USUAL_SECONDS)
        {
            this.sounds = sounds;
            this.clock = clock;
            this.secondsToCome = secondsToCome;
            this.secondsToGo = secondsToGo;
        }

        /// <inheritdoc/>
        public bool IsPaused { get; private set; }

        /// <inheritdoc/>
        public int Pauses { get; private set; }

        private bool ComesAtOnce => secondsToCome <= 0f;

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
            GoAway(secondsToGo);
            bool hasName = !string.IsNullOrEmpty(name);
            if (level != null)
            {
                level.Music = hasName ? name : null;
            }

            if (!hasName)
            {
                return;
            }

            track = name;
            this.volume = volume > 0f ? volume : 0f;
            this.isLooped = isLooped;
            isBeingRead = true;
            if (!sounds.IsRead(name))
            {
                sounds.Ahead(name);
            }

            BeginWhenRead();
        }

        /// <inheritdoc/>
        public void End(float? seconds = null)
        {
            GoAway(seconds ?? secondsToGo);
            Play(string.Empty);
        }

        /// <inheritdoc/>
        public void Pause()
        {
            Pauses++;
            if (track == null)
            {
                return;
            }

            IsPaused = true;
            StandStillAtNothing();
        }

        /// <inheritdoc/>
        public void Resume()
        {
            IsPaused = false;
            if (isStill)
            {
                isStill = false;
                sounds.Bend(number, 1f, 1f, 0f);
            }

            if (number != 0 && ComesAtOnce)
            {
                Take(1f);
            }
        }

        /// <inheritdoc/>
        public void Frame(Halt halt)
        {
            BeginWhenRead();
            ForgetIfOver();
            float goal = IsPaused ? 0f : 1f;
            if (halt == Halt.All || number == 0 || share == goal)
            {
                return;
            }

            // One that comes at once is never on its way up here.
            float seconds = Math.Min(clock.RealSeconds, LONGEST_FRAME);
            Take(IsPaused
                ? Math.Max(share - seconds / secondsToGo, 0f)
                : Math.Min(share + seconds / secondsToCome, 1f));
            StandStillAtNothing();
        }

        // One that was paused while it was being read waits from its beginning on, and nobody hears it before.
        private void BeginWhenRead()
        {
            if (!isBeingRead || !sounds.IsRead(track))
            {
                return;
            }

            isBeingRead = false;
            isStill = false;
            share = ComesAtOnce && !IsPaused ? 1f : 0f;
            number = sounds.Play(SoundCue.Everywhere(track, share * volume, isLooped, SoundKind.Music));
            if (number == 0)
            {
                Forget();
                return;
            }

            StandStillAtNothing();
        }

        // The track is left to the sounds, which end it. From half its volume that takes half of the whole way.
        private void GoAway(float secondsOfWholeWay)
        {
            if (number != 0)
            {
                sounds.End(number, share * secondsOfWholeWay);
            }

            Forget();
        }

        // The track has this share of its volume from now on.
        private void Take(float share)
        {
            this.share = share;
            sounds.Fade(number, share * volume, share * volume, 0f);
        }

        private void StandStillAtNothing()
        {
            if (number != 0 && IsPaused && !isStill && share <= 0f)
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
            isBeingRead = false;
            share = 0f;
            IsPaused = false;
            isStill = false;
        }
    }
}

using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>A sound that was begun: from where and how loud it is heard, and how far on it is.</summary>
    internal sealed class ActiveSound
    {
        /// <summary>What goes over evenly goes on by no more than these seconds in a frame.</summary>
        public const float LONGEST_STEP = 0.1f;

        private const float HALF = 0.5f;

        private readonly HeardSound heard;
        private readonly SoundKind kind;
        private SoundCue cue;
        private Reach reach;
        private Slide volume;
        private Slide rate = Slide.At(1f);
        private Muffling muffling;
        private Vector3 place;
        private bool isFaded;
        private bool isEnding;

        /// <param name="number">0 for a hum, which nobody can ask for.</param>
        public ActiveSound(int number, in SoundCue cue, Sound sound)
        {
            Number = number;
            heard = new HeardSound(sound, cue.IsLooped);
            kind = SoundKinds.Of(cue);
            place = cue.Source != null ? MiddleOf(cue.Source, 1f) : cue.Place ?? Vector3.Zero;
            Tune(cue);
        }

        public int Number { get; }

        public ref readonly SoundCue Cue => ref cue;

        public bool IsHum => Number == 0;

        public bool IsMusic => kind == SoundKind.Music;

        /// <summary>Whether it is heard everywhere because it was asked for without anybody and any place.</summary>
        public bool IsNowhere => cue.Source == null && cue.Place == null;

        /// <summary>Whether no frame has had it yet.</summary>
        public bool IsNew { get; private set; } = true;

        /// <summary>Whether it stands still with the game, as it had begun before.</summary>
        public bool IsOfHaltedGame { get; set; }

        public bool IsOver { get; private set; }

        /// <summary>
        /// Whether a new cue only changes it: both go on and on with the same sound, and nobody is taking it away.
        /// </summary>
        public bool GoesOnWith(in SoundCue next) =>
            cue.IsLooped && next.IsLooped && !isEnding && IsCalled(next.Name);

        /// <summary>Whether it was asked for by this name.</summary>
        public bool IsCalled(string name) => string.Equals(cue.Name, name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Takes the volume and the attenuation of a cue. A volume that it was given later stays.</summary>
        public void Tune(in SoundCue cue)
        {
            this.cue = cue;
            float attenuation = cue.Attenuation ?? SoundWords.AttenuationOf(cue.Source);
            reach = new Reach(IsNowhere ? 0f : attenuation);
            if (!isFaded)
            {
                volume = Slide.At(Shares.Of(cue.Volume ?? SoundWords.VolumeOf(cue.Source)));
            }
        }

        public void Fade(float from, float to, float seconds)
        {
            if (!isEnding)
            {
                isFaded = true;
                volume = new Slide(Shares.Of(from), Shares.Of(to), seconds);
            }
        }

        public void Bend(float from, float to, float seconds) =>
            rate = new Slide(Math.Max(from, 0f), Math.Max(to, 0f), seconds);

        /// <summary>Takes one that is at nobody to another place.</summary>
        public void Move(Vector3 place)
        {
            if (cue.Source == null && cue.Place != null)
            {
                this.place = place;
            }
        }

        public void End(float seconds = 0f)
        {
            isEnding = isFaded = true;
            volume = new Slide(volume.Value, 0f, seconds);
            IsOver |= volume.IsThere;
        }

        /// <summary>Goes on by the time of a frame. In its first one it begins, and stays where it is.</summary>
        public void GoOn(float seconds, bool isStill)
        {
            if (!IsNew && !isStill)
            {
                // The time that has passed goes by the rate from before it is bent any further.
                heard.At += seconds * rate.Value;
                float step = Math.Min(seconds, LONGEST_STEP);
                volume.GoOn(step);
                rate.GoOn(step);
                IsOver |= isEnding && volume.IsThere;
                if (!(heard.At < heard.Sound.Seconds))
                {
                    IsOver |= !heard.IsLooped;
                    heard.At = heard.Sound.Seconds > 0f ? heard.At % heard.Sound.Seconds : 0f;
                }
            }

            heard.Rate = isStill ? 0f : rate.Value;
            IsNew = false;
        }

        /// <summary>
        /// Goes along with whom it is heard from, as he is drawn. When he is gone a looped one ends, and another stays
        /// where he was last.
        /// </summary>
        /// <param name="level">Null for none.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Follow(Level level, float share)
        {
            if (cue.Source == null)
            {
                return;
            }

            if (level != null && level.Find(cue.Source.Number) == cue.Source)
            {
                place = MiddleOf(cue.Source, share);
            }
            else
            {
                IsOver |= heard.IsLooped;
            }
        }

        /// <summary>Works out how it is heard in this frame.</summary>
        /// <param name="dim">What all is softer by.</param>
        public HeardSound Hear(Walls walls, Volumes volumes, float dim, bool isStill)
        {
            float left = 1f;
            if (!reach.IsEverywhere)
            {
                left = reach.At(Vector3.Distance(walls.Ear, place));
            }

            if (left > 0f && reach.IsWalled)
            {
                left *= muffling.Frame(walls, place, isStill);
            }
            else
            {
                muffling.Forget();
            }

            heard.Place = reach.IsEverywhere ? (Vector3?)null : place;
            heard.Loudness = volume.Value * left * volumes.Of(kind) * dim;
            return heard;
        }

        private static Vector3 MiddleOf(Entity entity, float share)
        {
            // In this way whoever stands is at just the same place in every frame, which spares the walls.
            Vector3 before = entity.PlaceBefore;
            return before + (entity.Place - before) * share + (entity.Lowest + entity.Highest) * HALF;
        }
    }
}

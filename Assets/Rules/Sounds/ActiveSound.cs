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

        private readonly SoundKind kind;
        private readonly SightNeed sightNeed;
        private readonly bool isOfWay;
        private HeardSound heard;
        private SoundCue cue;
        private Reach reach;
        private Slide volume;
        private Slide rate = Slide.At(1f);
        private Muffling muffling;
        private ShutOff.Answer lastAnswer;
        private Vector3 place;
        private bool isFaded;
        private bool isEnding;
        private bool hasGoneOn;
        private bool isLost;
        private bool endsAtItsEnd;
        private bool isTold;

        /// <param name="number">0 for a hum, which nobody can ask for.</param>
        /// <param name="isOfWay">
        /// Whether it is what something that moves by itself hums on its way. The game tells of such a one only once:
        /// when its source is shut off after that, it is over, and is not heard again when the source no longer is.
        /// </param>
        public ActiveSound(int number, in SoundCue cue, Sound sound, bool isOfWay = false)
        {
            Number = number;
            this.isOfWay = isOfWay;
            heard = new HeardSound(sound, cue.IsLooped);
            kind = SoundKinds.Of(cue);
            sightNeed = cue.Source != null ? SoundWords.SightNeedOf(cue.Source) : SightNeed.Never;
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

        /// <summary>
        /// Whether it waits to be heard: no frame has had it yet, or its source is shut off. It is not so for a loop
        /// that is only too far away, which begins again by itself.
        /// </summary>
        public bool IsUnheard => IsNew && !isTold;

        /// <summary>
        /// Whether its source was to be heard with something else since. Then it is over when that is shut off, as only
        /// the last is heard when the source no longer is.
        /// </summary>
        public bool IsFollowed { get; set; }

        /// <summary>Whether it stands still with the game, as it had begun before.</summary>
        public bool IsOfHaltedGame { get; set; }

        public bool IsOver { get; private set; }

        /// <summary>
        /// Whether it belongs to its source, as what it is heard with by itself and what a scene has it do, and so is
        /// not heard while that is shut off.
        /// </summary>
        public bool IsOfSource => BelongsToSource(cue);

        /// <summary>Whether it is to begin only when its source is shut off no more.</summary>
        public bool IsWaiting { get; private set; }

        /// <summary>
        /// Whether it is to begin only when another sound of its source has ended. Whoever keeps it says so anew for
        /// every frame.
        /// </summary>
        public bool IsHeldBack { get; set; }

        /// <summary>Whether its source was not shut off at some time since it was asked for.</summary>
        public bool HasComeThrough { get; private set; }

        /// <summary>Whether it goes on in this frame, and is heard if it is loud enough.</summary>
        public bool IsPlayed => !IsWaiting && !IsHeldBack && !isLost;

        // One that goes very far, or is the same everywhere, is heard of whoever is out of sight too.
        private bool MustBeSeen => !reach.IsHeardUnseen
            && (sightNeed == SightNeed.Always || (sightNeed == SightNeed.WhileOn && IsOn(cue.Source.Mover)));

        /// <summary>See <see cref="IsOfSource"/>.</summary>
        public static bool BelongsToSource(in SoundCue cue) =>
            cue.Source != null && (cue.Volume == null || cue.Channel > 0);

        /// <summary>
        /// Whether a new cue only changes it: both go on and on with the same sound, and nobody is taking it away.
        /// </summary>
        public bool GoesOnWith(in SoundCue next) =>
            cue.IsLooped && next.IsLooped && !isEnding && !endsAtItsEnd && IsCalled(next.Name);

        /// <summary>Whether it was asked for by this name.</summary>
        public bool IsCalled(string name) => string.Equals(cue.Name, name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Takes the volume and the attenuation of a cue. A volume that it was given later stays.</summary>
        public void Tune(in SoundCue cue)
        {
            this.cue = cue;
            float? attenuation = IsOfSource && cue.Attenuation is float given ? Reach.InSteps(given) : cue.Attenuation;
            reach = IsNowhere ? new Reach(0f)
                : attenuation is float own ? new Reach(own) : SoundWords.ReachOf(cue.Source);
            if (!isFaded)
            {
                volume = Slide.At(OwnVolume());
            }
        }

        /// <summary>Changes its volume evenly, but not while its source is shut off.</summary>
        public void Fade(float from, float to, float seconds)
        {
            if (!isEnding && !IsWaiting)
            {
                isFaded = true;
                volume = new Slide(Shares.Of(from), Shares.Of(to), seconds);
            }
        }

        /// <summary>Changes how fast it runs evenly, but not while it is shut off or too far away.</summary>
        public void Bend(float from, float to, float seconds)
        {
            if (!IsWaiting && !isLost)
            {
                rate = new Slide(Math.Max(from, 0f), Math.Max(to, 0f), seconds);
            }
        }

        /// <summary>Takes one that is at nobody to another place.</summary>
        public void Move(Vector3 place)
        {
            if (cue.Source == null && cue.Place != null)
            {
                this.place = place;
            }
        }

        /// <summary>Has a looped one end when it next comes to its end.</summary>
        public void LetEnd() => endsAtItsEnd |= heard.IsLooped;

        public void End(float seconds = 0f)
        {
            isEnding = isFaded = true;
            volume = new Slide(volume.Value, 0f, seconds);
            IsOver |= volume.IsThere;
        }

        /// <summary>
        /// Looks whether its source is shut off now, and whether it is too far from the ear. One that was heard until
        /// its source was shut off ends, but a looped one waits to begin again, with its own volume, unless its source
        /// was to be heard with something else since. One at a place of which nothing comes as far as the ear ends, even
        /// before it was heard, and a looped one begins again when it is near enough, if only for its last turn.
        /// </summary>
        public void Ask(ShutOff shutOff, Vector3 ear)
        {
            IsWaiting = IsOfSource && shutOff.Has(cue.Source, MustBeSeen, ref lastAnswer);
            isLost = !IsWaiting && !IsNowhere && reach.IsLostAt(Vector3.Distance(ear, place));
            isTold = !IsWaiting;
            if (IsWaiting)
            {
                IsOver |= isEnding || endsAtItsEnd || IsFollowed || !IsNew && !heard.IsLooped
                    || isOfWay && HasComeThrough;
                rate = Slide.At(1f);
                if (isFaded)
                {
                    isFaded = false;
                    volume = Slide.At(OwnVolume());
                }
            }
            else
            {
                HasComeThrough = true;
                IsOver |= isLost && (isEnding || endsAtItsEnd && !IsNew || !heard.IsLooped);
            }

            if ((IsWaiting || isLost) && !IsNew)
            {
                heard = new HeardSound(heard.Sound, heard.IsLooped);
                muffling.Forget();
                hasGoneOn = false;
                IsNew = true;
            }
        }

        /// <summary>
        /// The time of a frame in which it is not played. While it is too far away, what changes its volume goes on all
        /// the same. How fast it runs counts then only as long as it changes, as in the game.
        /// </summary>
        public void PassUnplayed(float seconds)
        {
            if (isLost)
            {
                float step = Math.Min(seconds, LONGEST_STEP);
                volume.GoOn(step);
                rate.GoOn(step);
                rate = rate.IsThere ? Slide.At(1f) : rate;
            }
        }

        /// <summary>Goes on by the time of a frame. In its first one it begins, and stays where it is.</summary>
        public void GoOn(float seconds, bool isStill)
        {
            if (!IsNew && !isStill)
            {
                // The time that has passed goes by the rate from before it is bent any further. When the frame in which
                // it began was long, most of that lay before it.
                float step = Math.Min(seconds, LONGEST_STEP);
                heard.At += (hasGoneOn ? seconds : step) * rate.Value;
                hasGoneOn = true;
                volume.GoOn(step);
                rate.GoOn(step);
                IsOver |= isEnding && volume.IsThere;
                if (!(heard.At < heard.Sound.Seconds))
                {
                    IsOver |= !heard.IsLooped || endsAtItsEnd;
                    heard.At = !heard.IsLooped ? heard.Sound.Seconds
                        : heard.Sound.Seconds > 0f ? heard.At % heard.Sound.Seconds : 0f;
                }
            }

            heard.Rate = isStill ? 0f : rate.Value;
            IsNew = false;
        }

        /// <summary>
        /// Goes along with whom it is heard from, as he is drawn. When he is gone a looped one ends and one that waits,
        /// and another stays where he was last.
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
                IsOver |= heard.IsLooped || IsWaiting;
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

            if (left > 0f && reach.IsPlaced)
            {
                left *= muffling.Frame(walls, place, isStill);
            }
            else
            {
                muffling.Forget();
            }

            heard.Place = reach.IsPlaced ? place : (Vector3?)null;
            heard.Loudness = volume.Value * left * volumes.Of(kind) * dim;
            return heard;
        }

        private float OwnVolume()
        {
            float loud = cue.Volume ?? SoundWords.VolumeOf(cue.Source);
            return IsOfSource ? Shares.InSteps(loud) : Shares.Of(loud);
        }

        private static bool IsOn(Motion mover) => mover != null && (mover.IsOn || mover.StaysOn);

        private static Vector3 MiddleOf(Entity entity, float share)
        {
            // In this way whoever stands is at just the same place in every frame, which spares the walls.
            Vector3 before = entity.PlaceBefore;
            return before + (entity.PlaceNext - before) * share + (entity.Lowest + entity.Highest) * HALF;
        }
    }
}

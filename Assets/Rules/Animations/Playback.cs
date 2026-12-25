using System;
using Overdue.Models;

namespace Overdue.Animations
{
    /// <summary>
    /// A sequence as somebody plays it: how he goes over to it from what he showed, how far he is in it, and what he
    /// shows of his model at that.
    /// </summary>
    internal sealed class Playback
    {
        // The rounding of times that are added up, in frames.
        private const double ROUNDING = 0.0001;
        private const float MIDDLE = 0.5f;

        // How far from his way the frame may be that he goes over to, in frames. At first it is a little more than to
        // the nearest one, so that it does not change to and fro. Later it is more, as a change would be seen then: a
        // frame, but no more than this share of a round.
        private const double OFF_AT_FIRST = 0.6;
        private const double OFF_LATER = 1;
        private const double OFF_IN_ROUNDS = 0.15;

        // How much faster or slower his feet go until they are where his way has brought him.
        private const double CATCHING_UP = 0.25;

        private int frameCount;
        private Sequence sequence;

        // Whether it goes round and round, and does not stay at its last frame.
        private bool isRound;

        // Whether nothing of this model has been shown yet, from which he could go over.
        private bool isEmpty = true;

        // The frame that he comes from, and how much of the way over from it is done, from 0 to 1.
        private int from;
        private double over;

        // How far he is in the sequence, in frames; while he goes over, the frame that he comes to.
        private double place;

        // How far his way has brought him in it, for one whose feet keep to that; for others the same.
        private double gone;

        /// <summary>What he shows.</summary>
        public Moment Moment { get; private set; }

        /// <summary>He has another model, or his first one: he begins at once with whatever comes next.</summary>
        public void Forget(int frameCount)
        {
            this.frameCount = frameCount;
            isEmpty = true;
        }

        /// <summary>Whether it is this sequence that he goes round in.</summary>
        public bool GoesRound(Sequence other) =>
            !isEmpty && isRound && other.First == sequence.First && other.Count == sequence.Count;

        /// <summary>Goes over to a sequence and round in it, until something else comes.</summary>
        public void GoRound(Sequence next)
        {
            over = isEmpty ? 1 : 0;
            Begin(next);
            isRound = true;
        }

        /// <summary>Goes over to a sequence and to its last frame, which he keeps.</summary>
        public void GoThrough(Sequence next)
        {
            Begin(next);
            isRound = false;
            over = 0;
        }

        /// <summary>Shows a frame of the model at once, and keeps it.</summary>
        public void Keep(int frame)
        {
            Begin(new Sequence(null, frame, 1));
            isRound = false;
            over = 1;
        }

        /// <summary>Goes on by some time.</summary>
        /// <param name="frames">How many frames on he is in that time, when he has gone over already.</param>
        /// <param name="keepsUp">
        /// Whether they count while he goes over too, as for one whose feet are to be where his way has brought him.
        /// He then comes to the frame that is nearest to that, and not to the first.
        /// </param>
        public void GoOn(double seconds, double frames, bool keepsUp = false)
        {
            if (over < 1)
            {
                frames = GoOver(seconds, frames, keepsUp);
            }

            if (over < 1)
            {
                Show();
                return;
            }

            place += frames;
            gone = keepsUp ? gone + frames : place;
            place += Math.Clamp(gone - place, -CATCHING_UP * frames, CATCHING_UP * frames);
            if (isRound && place >= sequence.Count)
            {
                double rounds = Math.Floor(place / sequence.Count) * sequence.Count;
                place -= rounds;
                gone -= rounds;
            }

            Show();
        }

        /// <summary>Whether he has come to the last frame of what he goes through.</summary>
        /// <param name="left">The seconds that have passed since then.</param>
        public bool IsOver(out double left)
        {
            double beyond = place - (sequence.Count - 1);
            left = Math.Max(beyond, 0) / Sequence.PACE;
            return !isRound && over >= 1 && beyond >= -ROUNDING;
        }

        // Goes over by some time, and gives back how many of the frames are left for what comes after that.
        private double GoOver(double seconds, double frames, bool keepsUp)
        {
            // Going over takes as long as a frame.
            double passed = seconds * Sequence.PACE;
            double left = 1 - over;
            bool isOver = passed >= left - ROUNDING;
            double used = isOver && passed > left ? frames * left / passed : frames;
            over = isOver ? 1 : over + passed;
            if (keepsUp && passed > 0)
            {
                // The speed may change on the way, and with it the frame that he will have come to by then.
                gone += used;
                double end = gone + frames / passed * (1 - over);
                double off = over < MIDDLE ? OFF_AT_FIRST : Math.Min(OFF_LATER, OFF_IN_ROUNDS * sequence.Count);
                place = Math.Abs(end - place) > off ? Math.Round(end) : place;
            }

            return frames - used;
        }

        private void Begin(Sequence next)
        {
            sequence = next;
            place = 0;
            gone = 0;
            from = isEmpty ? FrameAt(0) : Moment.Share < MIDDLE ? Moment.Frame : Moment.Next;
            isEmpty = false;
        }

        private void Show()
        {
            int frame = (int)place;
            if (over < 1)
            {
                Moment = new Moment(from, FrameAt(frame % sequence.Count), (float)over);
            }
            else if (isRound)
            {
                Moment = new Moment(FrameAt(frame), FrameAt((frame + 1) % sequence.Count), (float)(place - frame));
            }
            else if (frame >= sequence.Count - 1)
            {
                Moment = new Moment(FrameAt(sequence.Count - 1));
            }
            else
            {
                Moment = new Moment(FrameAt(frame), FrameAt(frame + 1), (float)(place - frame));
            }
        }

        // A frame of the sequence as one of the model; its first for one that the model does not have.
        private int FrameAt(int index)
        {
            int frame = sequence.First + index;
            return frame >= 0 && frame < frameCount ? frame : 0;
        }
    }
}

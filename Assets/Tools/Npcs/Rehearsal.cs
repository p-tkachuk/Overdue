using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Timing;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// What the guest in the viewer's room is asked to play, and how: round and round or once, on or back, and frame
    /// by frame. How it is to be played stays when another guest comes.
    /// </summary>
    internal sealed class Rehearsal
    {
        private readonly Clock clock;
        private Guest guest;

        // How many frames it has gone back, and until when that was counted.
        private double back;
        private double countedAt;

        public Rehearsal(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>Whether it begins again when it is over.</summary>
        public bool Loops { get; set; } = true;

        /// <summary>Whether it stays at its end, when it does not begin again.</summary>
        public bool HoldsEnd { get; set; }

        /// <summary>
        /// Whether it is played from its end to its beginning. That goes from frame to frame, without what is between
        /// two of them.
        /// </summary>
        public bool GoesBack { get; set; }

        public bool IsPaused { get; private set; }

        /// <summary>The index of what was chosen among the sequences of the model; -1 when nothing was.</summary>
        public int Chosen { get; private set; } = -1;

        /// <summary>What the model of the guest can do; nothing without one.</summary>
        public IReadOnlyList<Sequence> Sequences => guest?.Model.Sequences ?? Array.Empty<Sequence>();

        /// <summary>Another guest comes, or null for nobody. As long as nothing is chosen, they stand.</summary>
        public void Take(Guest next)
        {
            guest = next;
            Chosen = -1;
            IsPaused = false;
        }

        public void Play(int index)
        {
            Chosen = index;
            IsPaused = false;
            back = 0;
            countedAt = clock.Now;
            Sequence sequence = Sequences[index];
            if (GoesBack)
            {
                Show(sequence.First + sequence.Count - 1);
                return;
            }

            guest.Entity.Animation.Ask(new Act(
                sequence.Name, Loops ? ActKind.Loop : HoldsEnd ? ActKind.Hold : ActKind.Once));
        }

        /// <summary>Nothing is chosen any more: the guest stands.</summary>
        public void Clear()
        {
            Chosen = -1;
            IsPaused = false;
            guest?.Entity.Animation.Clear();
        }

        /// <summary>Stays at the frame that is seen, or plays what was chosen again from its beginning.</summary>
        public void TogglePause()
        {
            if (guest == null)
            {
                return;
            }

            if (!IsPaused)
            {
                IsPaused = true;
                Show(guest.Entity.Look.Moment.Frame);
            }
            else if (Chosen >= 0)
            {
                Play(Chosen);
            }
            else
            {
                Clear();
            }
        }

        /// <summary>
        /// Stays at a frame so many after the one that is seen, or before it, and goes round within the sequence.
        /// </summary>
        public void Step(int by)
        {
            if (guest == null)
            {
                return;
            }

            IsPaused = true;
            int frame = guest.Entity.Look.Moment.Frame;
            Sequence within = SequenceOf(frame) ?? new Sequence(null, 0, guest.Model.FrameCount);
            int next = (frame - within.First + by) % within.Count;
            Show(within.First + (next < 0 ? next + within.Count : next));
        }

        /// <summary>One frame of the program: goes on with what is played back.</summary>
        public void Frame()
        {
            double passed = clock.Now - countedAt;
            countedAt = clock.Now;
            if (!GoesBack || IsPaused || Chosen < 0 || guest == null)
            {
                return;
            }

            Sequence sequence = Sequences[Chosen];
            back += passed * Sequence.PACE;
            if (back >= sequence.Count)
            {
                if (!Loops && !HoldsEnd)
                {
                    guest.Entity.Animation.Clear();
                    return;
                }

                back = Loops ? back % sequence.Count : sequence.Count - 1;
            }

            Show(sequence.First + sequence.Count - 1 - (int)back);
        }

        /// <summary>The sequence that has a frame of the model; null when none has.</summary>
        public Sequence? SequenceOf(int frame)
        {
            foreach (Sequence sequence in Sequences)
            {
                if (frame >= sequence.First && frame < sequence.First + sequence.Count)
                {
                    return sequence;
                }
            }

            return null;
        }

        private void Show(int frame)
        {
            if (guest.Entity.Animation.Asked.Count == 0 || guest.Entity.Animation.Asked[0].Kind != ActKind.Frame
                || guest.Entity.Animation.Asked[0].Frame != frame)
            {
                guest.Entity.Animation.Ask(new Act(null, ActKind.Frame, frame: frame));
            }
        }
    }
}

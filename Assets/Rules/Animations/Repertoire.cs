using System.Collections.Generic;
using Overdue.Models;

namespace Overdue.Animations
{
    /// <summary>What a model can do: finds its sequences by the names that others have for them.</summary>
    internal sealed class Repertoire
    {
        private const string TURN = "turn_l";
        private const string BACKWARDS = "walk_b";
        private const string RUN = "run_a";
        private const string FROM_STANDING = "a2w_a";
        private const string JUMP = "jump_a";

        private readonly List<(SequenceName Name, Sequence Sequence)> sequences =
            new List<(SequenceName, Sequence)>();

        public Repertoire(IModel model)
        {
            FrameCount = model.FrameCount;
            for (int index = 0; index < model.Sequences.Count; index++)
            {
                Sequence sequence = model.Sequences[index];
                if (sequence.Count > 0)
                {
                    sequences.Add((new SequenceName(sequence.Name), sequence));
                }
            }

            Turn = Find(TURN);
            Backwards = Find(BACKWARDS);
            Run = Find(RUN);
            FromStanding = Find(FROM_STANDING);
            Jump = Find(JUMP);
        }

        /// <summary>The model's first frame, for one whose model does not have what he is to show.</summary>
        public static Sequence FirstFrame => new Sequence(null, 0, 1);

        public int FrameCount { get; }

        /// <summary>For one who turns on the spot. Null, as those below, when the model has nothing for it.</summary>
        public Sequence? Turn { get; }

        public Sequence? Backwards { get; }

        public Sequence? Run { get; }

        /// <summary>For one who begins to walk, and as long as he walks on.</summary>
        public Sequence? FromStanding { get; }

        /// <summary>For one who goes up or down through the air.</summary>
        public Sequence? Jump { get; }

        /// <summary>
        /// The sequence that a name means: the one that does the same in the same way, or else the first that does the
        /// same. Null when there is none.
        /// </summary>
        public Sequence? Find(string name)
        {
            var wanted = new SequenceName(name);
            Sequence? first = null;
            for (int index = 0; index < sequences.Count; index++)
            {
                (SequenceName other, Sequence sequence) = sequences[index];
                if (wanted.IsSameDoing(other))
                {
                    if (wanted.HasLetterOf(other))
                    {
                        return sequence;
                    }

                    first ??= sequence;
                }
            }

            return first;
        }
    }
}

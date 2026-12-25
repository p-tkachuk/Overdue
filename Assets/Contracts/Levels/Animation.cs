using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// What an entity plays, and what waits to be played. Scenes, talks, orders, walks and battles ask here for what
    /// somebody is to do; the part Animations plays it, and takes out what is over. As long as nobody has asked for
    /// anything, somebody is animated by how he moves.
    /// </summary>
    /// <remarks>
    /// A sequence is named as models name theirs: what is done and a letter for the way it is done, such as "walk_b".
    /// </remarks>
    public sealed class Animation
    {
        /// <summary>
        /// As many are kept in <see cref="Asked"/>; one more is not taken. What waits behind a loop waits for good, and
        /// must not pile up.
        /// </summary>
        public const int MOST = 10;

        private const string STANDING = "amb_a";
        private const char BEFORE_LETTER = '_';

        private readonly List<Act> asked = new List<Act>();

        /// <summary>
        /// What it does when nothing else is to be done: how somebody stands, as a rule. A change is seen at once on one
        /// who goes by how it moves. On one who loops this because nothing is left in <see cref="Asked"/> it is not seen
        /// before something else has been played.
        /// </summary>
        public string Own { get; set; } = STANDING;

        /// <summary>
        /// Whether it goes by what it was asked for, and not by how it moves. That lasts until <see cref="Clear"/>:
        /// when nothing is left in <see cref="Asked"/> it goes on with <see cref="Own"/>.
        /// </summary>
        public bool IsAsked { get; private set; }

        /// <summary>What it was asked for: the first one is played, the others wait.</summary>
        public IReadOnlyList<Act> Asked => asked;

        /// <summary>
        /// Goes up each time the first of <see cref="Asked"/> is another one than before, or there is none any more.
        /// </summary>
        public int Changes { get; private set; }

        /// <summary>
        /// How many that were to be played once, or held, are over: played to their end, or broken off by another one.
        /// Who waits for the end of something watches this.
        /// </summary>
        public int Finished { get; private set; }

        /// <summary>Asks for something. It is played when all before it is over, or at once.</summary>
        public void Ask(Act act)
        {
            IsAsked = true;
            if (act.IsAtOnce)
            {
                if (asked.Count > 0 && (asked[0].Kind == ActKind.Once || asked[0].Kind == ActKind.Hold))
                {
                    Finished++;
                }

                asked.Clear();
            }

            if (asked.Count < MOST)
            {
                asked.Add(act);
            }

            if (asked.Count == 1)
            {
                Changes++;
            }
        }

        /// <summary>
        /// Makes a sequence its own and loops it at once: what the word "default_anim" of a map or a dialog is for. A
        /// name without a letter changes nothing, and what is written behind the letter does not count.
        /// </summary>
        public void TakeAsOwn(string sequence)
        {
            int end = sequence.IndexOf(BEFORE_LETTER);
            if (end > 0 && end + 1 < sequence.Length)
            {
                Own = sequence.Substring(0, end + 2);
                Ask(new Act(Own, ActKind.Loop));
            }
        }

        /// <summary>Forgets all that was asked for: from now on it goes by how it moves.</summary>
        public void Clear()
        {
            IsAsked = false;
            asked.Clear();
            Changes++;
        }

        /// <summary>The first of <see cref="Asked"/> is over. For the part Animations alone.</summary>
        public void Finish()
        {
            asked.RemoveAt(0);
            Finished++;
            Changes++;
        }
    }

    /// <summary>Something that somebody is asked to play.</summary>
    public readonly struct Act
    {
        /// <param name="sequence">See <see cref="Sequence"/>.</param>
        /// <param name="isAtOnce">Whether it breaks off what is played, and takes the place of all that waits.</param>
        public Act(string sequence, ActKind kind, bool isAtOnce = true, int frame = 0)
        {
            Sequence = sequence;
            Kind = kind;
            IsAtOnce = isAtOnce || kind == ActKind.Frame;
            Frame = frame;
        }

        /// <summary>The name of the sequence, such as "talk_a"; null for one frame of the whole model.</summary>
        public string Sequence { get; }

        public ActKind Kind { get; }

        /// <summary>Whether it breaks off what is played. A <see cref="ActKind.Frame"/> always does.</summary>
        public bool IsAtOnce { get; }

        /// <summary>
        /// For <see cref="ActKind.Frame"/>: which frame, from 0 for the first of the sequence, or of the model.
        /// </summary>
        public int Frame { get; }
    }

    /// <summary>How something is played.</summary>
    public enum ActKind
    {
        /// <summary>From its first frame to its last.</summary>
        Once,

        /// <summary>Again and again. What waits behind it waits until something is asked for at once.</summary>
        Loop,

        /// <summary>From its first frame to its last, which is then kept as if it were a loop.</summary>
        Hold,

        /// <summary>A single frame, kept in the same way.</summary>
        Frame,
    }
}

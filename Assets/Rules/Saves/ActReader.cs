using Overdue.Animations;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Reads what somebody plays by themselves, and what they were asked to play.</summary>
    internal sealed class ActReader
    {
        private static readonly string USUAL = new Animation().Own;

        private readonly IAnimations animations;

        public ActReader(IAnimations animations)
        {
            this.animations = animations;
        }

        /// <param name="animation">That of somebody new, who may loop what the map says already.</param>
        public void Read(in SavedEntity saved, Animation animation)
        {
            Piece numbers = saved.Numbers;
            animation.Clear();
            animation.Own = NameAt(numbers, EntityPlaces.OWN_NUMBER, EntityPlaces.OWN_LETTER) ?? USUAL;
            if ((numbers.Byte(EntityPlaces.IS_ASKED) & EntityBits.HAS_ANY) == 0)
            {
                return;
            }

            int bits = numbers.Short(EntityPlaces.ASKED_BITS);
            int frame = numbers.Short(EntityPlaces.ASKED_FRAME);
            if ((bits & EntityBits.IS_FRAME_OF_MODEL) != 0)
            {
                animation.Ask(new Act(null, ActKind.Frame, frame: frame));
                return;
            }

            string sequence = NameAt(numbers, EntityPlaces.ASKED_NUMBER, EntityPlaces.ASKED_LETTER);
            if (sequence != null)
            {
                ActKind kind = KindOf(bits);
                animation.Ask(new Act(sequence, kind, frame: kind == ActKind.Frame ? frame : 0));
            }
        }

        private static ActKind KindOf(int bits)
        {
            if ((bits & EntityBits.IS_FRAME) != 0)
            {
                return ActKind.Frame;
            }

            if ((bits & EntityBits.HOLDS) != 0)
            {
                return ActKind.Hold;
            }

            return (bits & EntityBits.LOOPS) != 0 ? ActKind.Loop : ActKind.Once;
        }

        private string NameAt(in Piece numbers, int number, int letter) =>
            animations.NameOf(numbers.Byte(number), (char)numbers.Byte(letter));
    }
}

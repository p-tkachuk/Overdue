using Overdue.Animations;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what somebody plays by themselves, and what they were asked to play. What waits behind that is lost.
    /// </summary>
    internal sealed class ActWriter
    {
        // A frame of the whole model is of no sequence, which is written as this one.
        private const int NO_NUMBER = 0;
        private const char NO_LETTER = 'a';

        private readonly IAnimations animations;

        public ActWriter(IAnimations animations)
        {
            this.animations = animations;
        }

        public void Write(EntityChange change)
        {
            Animation now = change.Now.Animation;
            if (now.Own != change.Was.Animation.Own && NumberOf(now.Own) is int number)
            {
                change.Numbers.Byte(EntityPlaces.OWN_NUMBER, number);
                change.Numbers.Byte(EntityPlaces.OWN_LETTER, LetterOf(now.Own));
            }

            Act? act = PlayedBy(now);
            if (!IsSame(act, PlayedBy(change.Was.Animation)))
            {
                WriteAsked(change, act);
            }
        }

        private void WriteAsked(EntityChange change, Act? asked)
        {
            Draft numbers = change.Numbers;
            bool isOfModel = asked is Act one && one.Kind == ActKind.Frame && one.Sequence == null;
            int? number = isOfModel ? NO_NUMBER : NumberOf(asked?.Sequence);
            int before = change.Saved.Numbers.Byte(EntityPlaces.IS_ASKED);
            if (!(asked is Act act) || !(number is int known))
            {
                numbers.Byte(EntityPlaces.IS_ASKED, before & ~EntityBits.HAS_ANY);
                return;
            }

            numbers.Byte(EntityPlaces.IS_ASKED, (before | EntityBits.HAS_ANY) ^ EntityBits.TURNS_OVER);
            numbers.Byte(EntityPlaces.ASKED_NUMBER, known);
            numbers.Byte(EntityPlaces.ASKED_LETTER, isOfModel ? NO_LETTER : LetterOf(act.Sequence));
            numbers.Short(EntityPlaces.ASKED_BITS, EntityBits.IS_ASKED_FOR | BitsOf(act.Kind, isOfModel));
            numbers.Short(EntityPlaces.ASKED_FRAME, FrameOf(act));
        }

        // Who has played all that he was asked for goes on with his own.
        private static Act? PlayedBy(Animation animation)
        {
            if (!animation.IsAsked)
            {
                return null;
            }

            return animation.Asked.Count > 0 ? animation.Asked[0] : new Act(animation.Own, ActKind.Loop);
        }

        private static bool IsSame(Act? one, Act? other)
        {
            if (!(one is Act now) || !(other is Act was))
            {
                return one.HasValue == other.HasValue;
            }

            return now.Sequence == was.Sequence && now.Kind == was.Kind && FrameOf(now) == FrameOf(was);
        }

        private static int BitsOf(ActKind kind, bool isOfModel) => kind switch
        {
            ActKind.Loop => EntityBits.LOOPS,
            ActKind.Hold => EntityBits.HOLDS,
            ActKind.Frame => isOfModel ? EntityBits.IS_FRAME_OF_MODEL : EntityBits.IS_FRAME,
            _ => 0,
        };

        private static int FrameOf(in Act act) => act.Kind == ActKind.Frame ? act.Frame : 0;

        private static char LetterOf(string sequence) => sequence[^1];

        // Null for one that has none, which no save can name.
        private int? NumberOf(string sequence)
        {
            int number = string.IsNullOrEmpty(sequence) ? 0 : animations.NumberOf(sequence);
            return number == 0 ? (int?)null : number;
        }
    }
}

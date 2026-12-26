using System;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that say what somebody plays.</summary>
    internal static class PlayOrders
    {
        // Where the line has its last two words.
        private const int AT_ONCE = 3;
        private const int HOLD = 4;

        private const char BEFORE_LETTER = '_';

        public static void AddTo(OrderBook book)
        {
            book.AddForSomebody("ANIM_PlayAnim", Play);
            book.AddForSomebody("ANIM_PlaySequence", PlayFirstOfKind);
            book.AddForSomebody("ANIM_ShowFrame", ShowFrame);
            book.AddForSomebody("ANIM_MakeSmart", Clear);
            book.AddForSomebody("ANIM_Stop", Clear);
            book.AddUnseen("ANIM_MakeStupid");
        }

        private static void Play(EnteredLevel level, Entity who, ICall call)
        {
            string sequence = call.Text(1);
            if (sequence.Length > 0)
            {
                who.Animation.Ask(new Act(sequence, KindOf(call), call.IsYes(AT_ONCE)));
            }
        }

        private static ActKind KindOf(ICall call)
        {
            if (call.IsYes(2))
            {
                return ActKind.Loop;
            }

            return call.IsYes(HOLD) ? ActKind.Hold : ActKind.Once;
        }

        // The game never gets to the letter, so the one that its data ask for has never been seen.
        private static void PlayFirstOfKind(EnteredLevel level, Entity who, ICall call)
        {
            string sequence = call.Text(1);
            if (sequence.Length > 0)
            {
                int line = sequence.IndexOf(BEFORE_LETTER);
                string kind = line < 0 ? sequence : sequence.Substring(0, line + 1);
                who.Animation.Ask(new Act(kind, ActKind.Once, isAtOnce: false));
            }
        }

        private static void ShowFrame(EnteredLevel level, Entity who, ICall call) =>
            who.Animation.Ask(new Act(null, ActKind.Frame, frame: Math.Max(0, WholeNumber.Of(call.Number(1)))));

        private static void Clear(EnteredLevel level, Entity who, ICall call) => who.Animation.Clear();
    }
}

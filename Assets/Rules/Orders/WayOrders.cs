using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that reckon with ways and angles.</summary>
    internal static class WayOrders
    {
        public static void AddTo(AimBook book)
        {
            book.AddForSomebody("AI_GetFRU", 10, AnswerWays);
            book.Add("VecToAngles", 6, (level, call) => call.AnswerThree(3, WholeAngles.Of(call.Three(0))));
        }

        private static void AnswerWays(AimedLevel level, Entity who, ICall call)
        {
            var ways = new Ways(who.Angles);
            call.AnswerThree(1, ways.Ahead);
            call.AnswerThree(4, ways.Right);
            call.AnswerThree(7, ways.Up);
        }
    }
}

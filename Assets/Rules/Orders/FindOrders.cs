using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that only ask who somebody is, or who is near.</summary>
    internal static class FindOrders
    {
        // Where the lines have the point and the variables for the answers.
        private const int POINT = 1;
        private const int NEAR_POINT = 4;
        private const int NEAR_SOMEBODY = 3;

        public static void AddTo(OrderBook book)
        {
            book.AddSearch("AI_GetEdictNumber", 1, (level, call) => level.Finder.ByName(call.Text(0)));
            book.AddSearch("AI_FindEntity", 0, (level, call) => level.Finder.ByNameOrClass(call.Text(1)));
            book.AddSearch("FindEntBySeq", 0, (level, call) => level.Finder.BySequence(call.Text(1)));
            book.AddSearch(
                "Ent_GetSpecificClosestToPoint", NEAR_POINT,
                (level, call) => level.Finder.NearestToPoint(call.Text(0), call.Three(POINT)));
            book.AddForSomebody("AI_GetClosestEntity", AnswerNearest);
        }

        private static void AnswerNearest(EnteredLevel level, Entity who, ICall call) =>
            call.AnswerWho(NEAR_SOMEBODY, level.Finder.NearestOfClass(call.Text(1), who.Place, call.Number(2)));
    }
}

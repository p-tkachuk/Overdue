using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The command that names the entry for two classes that meet.</summary>
    internal static class PairOrders
    {
        // A save has room for no more.
        private const int MOST = 9;

        public static void AddTo(AimBook book) => book.Add("SetCollisionCallback", 3, Name);

        private static void Name(AimedLevel level, ICall call)
        {
            string entry = call.Text(2);
            IList<ClassPair> pairs = level.Story.Pairs;
            if (pairs.Count < MOST)
            {
                pairs.Add(new ClassPair(call.Text(0), call.Text(1), entry));
            }
            else
            {
                level.Mistakes.Tell(call, "has no room for", entry);
            }
        }
    }
}

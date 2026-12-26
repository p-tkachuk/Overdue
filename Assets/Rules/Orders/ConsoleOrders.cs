using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The lines about the level that only the console has.</summary>
    internal static class ConsoleOrders
    {
        private const int WORDS_OF_PLACE = 3;

        public static void AddTo(OrderBook book)
        {
            book.Add("rca", Play);
            book.Add("goto", PutLeader);
        }

        private static void Play(EnteredLevel level, ICall call)
        {
            string sequence = call.Text(1);
            Entity who = level.Finder.ByNameOrClass(call.Text(0));
            if (who != null && sequence.Length > 0)
            {
                who.Animation.Ask(new Act(sequence, ActKind.Once, isAtOnce: false));
            }
        }

        private static void PutLeader(EnteredLevel level, ICall call)
        {
            Entity leader = level.Level.Leader;
            if (leader != null && call.Count == WORDS_OF_PLACE)
            {
                leader.PutAt(call.Three(0), leader.Angles);
            }
        }
    }
}

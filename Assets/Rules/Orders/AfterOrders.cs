using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that have an entry of the dialogs run when somebody is done.</summary>
    internal static class AfterOrders
    {
        public static void AddTo(OrderBook book)
        {
            book.AddForSomebody("AI_SetCompletionCallback", (level, who, call) => Wait(level.AfterWalks, who, call));
            book.AddForSomebody("ANIM_SetCallback", (level, who, call) => Wait(level.AfterPlays, who, call));
        }

        private static void Wait(WaitingEntries entries, Entity who, ICall call)
        {
            string entry = call.Text(1);
            if (entry.Length > 0)
            {
                entries.Set(who, entry);
            }
        }
    }
}

using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that keep somebody for a dialog, let go and take out of the level.</summary>
    internal sealed class HoldOrders
    {
        private readonly Holds holds;

        public HoldOrders(Holds holds) => this.holds = holds;

        public void AddTo(OrderBook book)
        {
            book.AddSearch("AI_GrabEntity", 1, Grab);
            book.AddForSomebody("AI_ReleaseEntity", Release);
            book.AddForSomebody("AI_DestroyEntity", Destroy);
        }

        private Entity Grab(EnteredLevel level, ICall call)
        {
            Entity who = level.Named(call, 0);
            if (who == null || who.IsKept())
            {
                // Also a leader of whom a window has let go since: he stays the player's.
                return who;
            }

            who.Keep();
            if (level.IsLeader(who))
            {
                holds.Take(Holder.Talk, Things.Leader);
            }

            return who;
        }

        private void Release(EnteredLevel level, Entity who, ICall call)
        {
            who.LetGoOn();
            if (level.IsLeader(who))
            {
                holds.LetGo(Holder.Talk, Things.Leader);
                level.Walks.Stop(who);
            }
        }

        private static void Destroy(EnteredLevel level, Entity who, ICall call)
        {
            if (!level.IsLeader(who))
            {
                level.Level.Remove(who);
            }
        }
    }
}

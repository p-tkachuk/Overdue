using Overdue.Asking;

namespace Overdue.Orders
{
    /// <summary>The lines about the level that both dialogs and the console have.</summary>
    internal static class LevelOrders
    {
        public static void AddTo(OrderBook book)
        {
            book.Add("target", UseNamed);
            book.Add("pathtarget", (level, call) => level.Level.CalledCorner = call.Text(0));
        }

        private static void UseNamed(EnteredLevel level, ICall call)
        {
            string name = call.Text(0);
            if (name.Length > 0)
            {
                level.Movers.UseNamed(name);
            }
        }
    }
}

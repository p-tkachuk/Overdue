using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// What dialogs read and change of the story's records: things and money, quests, shops, the figures and skills of
    /// the members. Kept by the part Orders, one for the program; asked by Play and Screens.
    /// </summary>
    /// <remarks>
    /// It adds its commands to the tables of the dialogs and of the console once, when it is made. Before the first
    /// story there is nothing that a command could change, and they do nothing.
    /// </remarks>
    public interface IStoryOrders
    {
        /// <summary>
        /// Takes up a story, a new one or one of a save, before the first entry of its dialogs runs. What was open or
        /// new in the story before is forgotten.
        /// </summary>
        void Begin(Story story);

        /// <summary>
        /// The shop that a dialog has opened, for as long as the party is in it; null for none. Screens shows it, and
        /// the player does nothing else meanwhile.
        /// </summary>
        IShopVisit Shop { get; }

        /// <summary>
        /// The player leaves the shop. It is gone, and the entry of the dialogs runs that was named for this. Nothing
        /// happens when no shop is open.
        /// </summary>
        void LeaveShop();

        /// <summary>
        /// Whether a dialog has given a quest since this was asked last, for the sign that tells the player.
        /// </summary>
        bool TakeNews();
    }
}

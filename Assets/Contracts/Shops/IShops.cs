using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// The rules of shops. A dialog makes a shop, says what it sells, and opens it; when the player leaves, it is gone.
    /// The facts are in the story's records, which these methods change. Kept by the part Shops; asked by Dialogs and
    /// by the screen of a shop.
    /// </summary>
    public interface IShops
    {
        /// <summary>Makes an empty shop, behind the others. One of the same name stays.</summary>
        void Make(ShopStock shops, string name);

        /// <summary>Makes the first shop of a name the active one, which the methods below are about.</summary>
        /// <returns>False when there is none. Then the active shop stays.</returns>
        bool Choose(ShopStock shops, string name);

        /// <summary>Adds to what the active shop sells.</summary>
        /// <returns>False, and nothing added, without an active shop or when the data has no such thing.</returns>
        bool Stock(ShopStock shops, string thing, int count);

        /// <summary>Lets the party trade with the active shop.</summary>
        /// <returns>
        /// Null without an active shop, and when it has nothing to sell and the party nothing that it would take. Then
        /// no screen opens, and who asked leaves the shop at once.
        /// </returns>
        IShopVisit Visit(Story story);

        /// <summary>The active shop is gone, and no other one takes its place.</summary>
        void Leave(ShopStock shops);
    }

    /// <summary>
    /// The party in a shop, for as long as its screen is open: the two lists with what the player has chosen in them.
    /// The story's things and money change with each trade, and not before. Nobody else changes them meanwhile.
    /// </summary>
    public interface IShopVisit
    {
        Shop Shop { get; }

        /// <summary>What the shop sells to the party.</summary>
        IShopSide Buying { get; }

        /// <summary>What the shop takes from the party.</summary>
        IShopSide Selling { get; }
    }

    /// <summary>One of the two lists of a shop.</summary>
    public interface IShopSide
    {
        IReadOnlyList<ShopLine> Lines { get; }

        /// <summary>
        /// The line that the player is at, counted from 0; -1 when there are no lines. A number beyond the list goes to
        /// its nearest line.
        /// </summary>
        int Selected { get; set; }

        /// <summary>What everything chosen costs, or brings.</summary>
        int Total { get; }

        /// <summary>Whether <see cref="Trade"/> would do something: something is chosen, and it can be paid.</summary>
        bool CanTrade { get; }

        /// <summary>Goes to a line and takes more of it, or fewer. A line that is not there changes nothing.</summary>
        /// <param name="change">How many more; below 0 for fewer. 0 only goes to the line.</param>
        void Choose(int line, int change);

        /// <summary>Whether one more of a line can be chosen. False when there is no such line.</summary>
        bool CanChooseMore(int line);

        /// <summary>Chooses nothing any more, on this side.</summary>
        void Clear();

        /// <summary>
        /// Buys or sells what is chosen. After it both sides have new lines, on which nothing is chosen. Does nothing
        /// unless <see cref="CanTrade"/>.
        /// </summary>
        void Trade();
    }

    /// <summary>A line of a shop's list. Nobody changes it: a list whose choice changes has another one.</summary>
    public sealed class ShopLine
    {
        public ShopLine(string name, string description, int count, int price, int owned, int chosen)
        {
            Name = name;
            Description = description;
            Count = count;
            Price = price;
            Owned = owned;
            Chosen = chosen;
        }

        /// <summary>The name of the thing's record. The shop shows it.</summary>
        public string Name { get; }

        /// <summary>What the shop says about it.</summary>
        public string Description { get; }

        /// <summary>How many the shop has, or when selling, the party.</summary>
        public int Count { get; }

        /// <summary>What one costs, or brings.</summary>
        public int Price { get; }

        /// <summary>How many the party has, carried and worn, when the list was made.</summary>
        public int Owned { get; }

        /// <summary>How many the player has chosen.</summary>
        public int Chosen { get; }

        /// <summary>What the chosen ones cost, or bring.</summary>
        public int Cost => Chosen * Price;
    }
}

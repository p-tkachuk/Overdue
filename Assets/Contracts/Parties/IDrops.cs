using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// What is in a chest, and what a beaten monster leaves behind. Its record says it, and chance has a say in it.
    /// Kept by the part Skills, one for the program; asked by Battles too.
    /// </summary>
    public interface IDrops
    {
        /// <summary>Draws once. Nobody has any of it before <see cref="Give"/>.</summary>
        /// <param name="record">Of the chest or the monster. One that says nothing about it gives nothing.</param>
        /// <param name="difficulty">
        /// How hard the game is: 1 is easy, 2 as usual and 3 hard. From 2 on there can be less.
        /// </param>
        Drop Draw(GameRecord record, double difficulty);

        /// <summary>Gives the party all of it, the money too.</summary>
        void Give(Party party, Drop drop);
    }

    /// <summary>What was drawn.</summary>
    public sealed class Drop
    {
        /// <param name="things">Null for none.</param>
        public Drop(int money, IReadOnlyList<DroppedThings> things = null)
        {
            Money = money;
            Things = things ?? Array.Empty<DroppedThings>();
        }

        public int Money { get; }

        /// <summary>In the order of the record. No two have the same name.</summary>
        public IReadOnlyList<DroppedThings> Things { get; }
    }

    /// <summary>So many things of a name.</summary>
    public readonly struct DroppedThings
    {
        /// <param name="name">As their own record writes it.</param>
        public DroppedThings(string name, int count = 1)
        {
            Name = name;
            Count = count;
        }

        public string Name { get; }

        public int Count { get; }
    }
}

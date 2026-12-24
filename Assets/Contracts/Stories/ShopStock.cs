using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Stories
{
    /// <summary>
    /// The shops that dialogs have made. One goes when it is left. Written by the parts Shops and Saves, and by
    /// Dialogs, which give a shop its picture and its slogan; read by everybody.
    /// </summary>
    public sealed class ShopStock
    {
        /// <summary>In the order in which they were made. Two can have the same name.</summary>
        public IList<Shop> All { get; } = new List<Shop>();

        /// <summary>The shop that the dialogs' commands are about; null for none.</summary>
        public Shop Active { get; set; }

        /// <summary>The first shop of a name, whose case counts; null for none.</summary>
        public Shop Find(string name) =>
            All.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.Ordinal));
    }

    public sealed class Shop
    {
        public Shop(string name) => Name = name;

        public string Name { get; }

        /// <summary>
        /// Its picture's file, as a dialog names it; null until one does. Not every copy has them all: whoever draws
        /// the shop has a picture for that. A save does not have it.
        /// </summary>
        public string Picture { get; set; }

        /// <summary>What the shop says about itself; null until a dialog says it. A save does not have it.</summary>
        public string Slogan { get; set; }

        /// <summary>What it sells, in the order in which it was added.</summary>
        public IList<Thing> Things { get; } = new List<Thing>();

        /// <summary>The types of things that a dialog said it does not take. Nothing in the game goes by it.</summary>
        public IList<string> Refused { get; } = new List<string>();

        /// <summary>A number that a save has about it and no part understands, written back as it was.</summary>
        public int Unread { get; set; }
    }
}

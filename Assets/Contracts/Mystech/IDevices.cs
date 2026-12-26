using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// The rules of MysTech devices: what is inside one, and putting bugs in and taking them out. What is inside is a
    /// value of the device's <see cref="Thing"/>, <see cref="OwnValue.INSIDE"/>, and which bug sits where is in the
    /// <see cref="BugBox"/> too; these methods keep both. Kept by the part MysTech; asked by Screens for the bench and
    /// the list of gear, by Battles, by Saves and by the debug menu. All calls come on one thread.
    /// </summary>
    public interface IDevices
    {
        /// <summary>
        /// What is inside a device now, as it stays: after a change it has to be asked for again. Null for a thing that
        /// is no device, for null, and without the tables.
        /// </summary>
        Device Look(Thing thing);

        /// <summary>Whether a device came with bugs that stay in it, so that the bench leaves it out.</summary>
        bool IsFixed(Thing thing);

        /// <summary>
        /// The devices for the bench: those carried, then those that the members wear, then those of the others, all
        /// but the fixed ones.
        /// </summary>
        IReadOnlyList<Thing> ForBench(Party party);

        /// <summary>The device that a bug sits in, carried or worn by anybody; null for a free one.</summary>
        Thing HolderOf(Party party, BoxedBug bug);

        /// <summary>Whether a bug could be put on a seat, if it was taken from where it sits now.</summary>
        Seating CanPut(Thing device, Seat seat, BoxedBug bug);

        /// <summary>
        /// Moves a bug to a seat, from wherever it is. The one that has the seat already comes out and is free. When it
        /// is refused nothing changes.
        /// </summary>
        Seating Put(Story story, Thing device, Seat seat, BoxedBug bug);

        /// <summary>Empties a seat. What sat there is free, or gone when it was the device's own.</summary>
        void TakeOut(Story story, Thing device, Seat seat);

        /// <summary>Takes a bug from its device.</summary>
        /// <returns>False when it was free.</returns>
        bool Free(Story story, BoxedBug bug);

        /// <summary>Takes out every bug.</summary>
        void Empty(Story story, Thing device);

        /// <summary>Opens a slot for a bug, or closes it. For the debug menu: the game never does it.</summary>
        void SetOpen(Story story, Thing device, int row, int column, bool isOpen);

        /// <summary>
        /// Gives each device of the party, carried and worn, that has no <see cref="OwnValue.INSIDE"/> yet the one that
        /// its record says, and frees every bug whose device the party does not have any more. A save has an inside for
        /// every device and names no other device, so this is called before one is written.
        /// </summary>
        void AddInsides(Story story);
    }

    public enum Seating
    {
        Done,

        /// <summary>The slot is not open.</summary>
        Closed,

        /// <summary>No bug in a slot covers the node.</summary>
        NotCovered,

        /// <summary>A bug of the opposite kind sits on another node.</summary>
        Opposed,

        /// <summary>It is no device.</summary>
        NoDevice,
    }
}

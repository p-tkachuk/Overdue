using System;

namespace Overdue.Holding
{
    /// <summary>Who can take hold of the player's things. Of several, the last one in this list has it.</summary>
    public enum Holder
    {
        Walking,

        /// <summary>He looks through the photo camera. It takes the keys and nothing else.</summary>
        Photographing,

        Talk,
        Battle,
        Scene,
        Menu,
        Tool,
    }

    [Flags]
    public enum Things
    {
        None = 0,
        Keys = 1,
        Pointer = 2,
        Leader = 4,
        View = 8,
        Time = 16,
    }

    /// <summary>
    /// The one table of who has the keys, the pointer, the leader and the view, and stops the time. Held by Play;
    /// written by whoever takes something, read by everybody.
    /// </summary>
    public sealed class Holds
    {
        private readonly Things[] taken = new Things[(int)Holder.Tool + 1];

        public void Take(Holder holder, Things things) => taken[(int)holder] |= things;

        public void LetGo(Holder holder, Things things) => taken[(int)holder] &= ~things;

        /// <summary>Nobody has anything any more. Asked by Play as a level is left.</summary>
        public void Clear() => Array.Clear(taken, 0, taken.Length);

        /// <summary>Who has one of the things now; <see cref="Holder.Walking"/> when nobody has taken it.</summary>
        /// <exception cref="ArgumentException">It is not one thing.</exception>
        public Holder Of(Things thing)
        {
            if (thing == Things.None || (thing & (thing - 1)) != 0)
            {
                throw new ArgumentException($"{thing} is not one thing.", nameof(thing));
            }

            for (int holder = taken.Length - 1; holder > 0; holder--)
            {
                if ((taken[holder] & thing) != 0)
                {
                    return (Holder)holder;
                }
            }

            return Holder.Walking;
        }
    }
}

using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// What a door, a train or something else that moves by itself is doing now, and what it does next. Held by its
    /// entity, so that a save has it; written by the part Movers, and by Saves when a level is made from one.
    /// </summary>
    public sealed class Motion
    {
        /// <summary>For what goes to and fro, such as a door: where on its way it is.</summary>
        public Stage Stage { get; set; }

        /// <summary>
        /// For what is on or off: whether a turning body turns, whether a train is on its way or waits at a corner to
        /// go on by itself, whether a lamp is lit, and whether a sound that goes on and on is heard.
        /// </summary>
        public bool IsOn { get; set; }

        /// <summary>
        /// The tick of the level (<see cref="Level.Ticks"/>) in which it does by itself what comes next: an open door
        /// shuts, a waiting train goes on, a zone can go off again. 0 while it waits for no tick.
        /// </summary>
        public long Due { get; set; }

        /// <summary>
        /// For a door that turns: its angles at the other end of its way. Some doors can go to either side, and it is
        /// decided anew each time that they set out.
        /// </summary>
        public Vector3 AwayAngles { get; set; }

        /// <summary>
        /// For a train: the corner of its way that it goes to, or will go to when it goes on. Null when there is none.
        /// </summary>
        public Entity Corner { get; set; }

        /// <summary>
        /// For a train: whether it has already set off what <see cref="Corner"/> has for it. For a zone that goes off
        /// as the leader comes in, such as an exit: whether it has, or he was in it from the beginning, and he has not
        /// been out of it since.
        /// </summary>
        public bool HasFired { get; set; }

        /// <summary>
        /// For a train: whether it was called to the corner that it goes to, or stands since then at the end of its
        /// way. The game counts such a one as on though it stands, so that it is still heard only in sight.
        /// </summary>
        public bool StaysOn { get; set; }

        /// <summary>For a lift, which sets out and arrives softly: how many units it went in the last tick.</summary>
        public float Step { get; set; }
    }

    /// <summary>
    /// Where something is that goes to and fro. Its home is where it is when the level is entered for the first time: a
    /// door that begins open is at home when it is open, and away when it is shut.
    /// </summary>
    public enum Stage
    {
        Home,
        Leaving,
        Away,
        Returning,
    }
}

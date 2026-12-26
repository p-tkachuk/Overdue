namespace Overdue.Levels
{
    /// <summary>
    /// What somebody does in a talk, and after it: he looks after the one he talked with, and then turns back. Held by
    /// his entity, so that a save has it; written by the part Talks, by Saves when a level is made from one, and by who
    /// ends his talk at once by taking it away.
    /// </summary>
    public sealed class TalkState
    {
        /// <summary>With whom he talks or has talked.</summary>
        public Entity With { get; set; }

        /// <summary>Whether the talk goes on. Then he stands, whatever else he has to do.</summary>
        public bool IsTalking { get; set; }

        /// <summary>
        /// Whether he is still turning to the other one. Once he faces him he keeps that way. What is left of it after a
        /// talk is not in a save.
        /// </summary>
        public bool Turns { get; set; }

        /// <summary>Whether he was told in this talk to stay as he is. That says what he does after it.</summary>
        public bool Stays { get; set; }

        /// <summary>
        /// After a talk: the tick of the level (<see cref="Level.Ticks"/>) until which he looks after the other one. 0
        /// when he does not.
        /// </summary>
        public long WatchesUntil { get; set; }

        /// <summary>After a talk: whether he turns back to <see cref="Entity.HomeYaw"/>.</summary>
        public bool TurnsBack { get; set; }
    }
}

namespace Overdue.Levels
{
    /// <summary>
    /// What somebody does who walks by ticks, and what he goes on with: the corners of a path, a wait, or an errand on
    /// which another part has sent him. Of these a wait comes first, then the errand, then whom he follows, then the
    /// path. Held by his entity, so that a save has it; written by the part Walks, and by Saves when a level is made
    /// from one.
    /// </summary>
    public sealed class WalkState
    {
        /// <summary>The corner of a path that he goes to. Null when he follows no path, or has come to its end.</summary>
        public Entity Corner { get; set; }

        /// <summary>Whether he runs to that corner.</summary>
        public bool IsRunning { get; set; }

        /// <summary>
        /// The tick of the level (<see cref="Level.Ticks"/>) in which his wait is over; until then he stands. 0 when he
        /// does not wait.
        /// </summary>
        public long StandsUntil { get; set; }

        /// <summary>
        /// The yaw to which he turns while he waits, in degrees. Null when he keeps the one he has, and once he faces that
        /// way.
        /// </summary>
        public float? TurnsTo { get; set; }

        /// <summary>The tick until which he stands before a door that he has used. 0 for none.</summary>
        public long DoorUntil { get; set; }

        /// <summary>How many ticks in a row have not brought him on, although he wanted to go.</summary>
        public int Refused { get; set; }

        /// <summary>
        /// Goes up each time a wait of his has run out or an errand is done, but not when something else took its place.
        /// Who waits for the end of something watches this.
        /// </summary>
        public int Finished { get; set; }

        /// <summary>
        /// Whether somebody has him, such as a dialog: he neither goes on along his path nor follows anybody until he is
        /// let go. A wait and an errand go on. Written by who has him.
        /// </summary>
        public bool IsKept { get; set; }

        /// <summary>What he has been sent to do; null for nothing.</summary>
        public Errand Errand { get; set; }

        /// <summary>
        /// Whether he is on a way that was found for him round what lies between, to his corner or on his errand.
        /// </summary>
        public bool IsOnWay { get; set; }

        /// <summary>
        /// For a way between two corners: the yaw to which he turns back at its end, before he goes on. Null when there
        /// is nothing to turn back to.
        /// </summary>
        public float? TurnsBackTo { get; set; }

        /// <summary>Whom he follows, on the way that one goes; null for nobody.</summary>
        public Entity Follows { get; set; }

        /// <summary>How far behind that one he keeps, in units along the way.</summary>
        public float Distance { get; set; }

        /// <summary>Whether he neither steps aside from others nor is stopped by them. Written by who asks for it.</summary>
        public bool PassesOthers { get; set; }

        /// <summary>
        /// Whether what stops only people, <see cref="Maps.Matter.PlayerFence"/> and
        /// <see cref="Maps.Matter.CharacterFence"/>, does not stop him. Written by who asks for it.
        /// </summary>
        public bool PassesFences { get; set; }
    }
}

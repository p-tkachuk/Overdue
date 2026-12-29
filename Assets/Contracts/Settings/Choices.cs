namespace Overdue.Settings
{
    /// <summary>
    /// What the player chooses in the start menu. What we add to the game or mend in it is off until it is turned on.
    /// Kept by App in a file of ours; changed by the start menu, read by the parts they are for when they need them, and
    /// never copied.
    /// </summary>
    public sealed class Choices
    {
        /// <summary>Whether a scene can be skipped.</summary>
        public bool CanSkipScenes { get; set; }

        /// <summary>
        /// Whether a door that the game's data lets go nowhere opens after all, so that one gets past it, and the way
        /// back from behind it ends where it should.
        /// </summary>
        public bool MendsStuckDoor { get; set; }

        /// <summary>
        /// Whether the door of a tower that the dialogs keep shut until nobody can walk through it any more opens once
        /// the tasks before it are done.
        /// </summary>
        public bool MendsTowerDoor { get; set; }

        /// <summary>
        /// Whether a condition of a dialog that misspells the answer it asks about reads that answer after all. So a
        /// trader does not offer a book again that the party has read.
        /// </summary>
        public bool MendsMisspeltAnswers { get; set; }

        /// <summary>Whether the screens that show advertisements play them, and do not stand still.</summary>
        public bool HasMovingBillboards { get; set; }

        /// <summary>Whether everything is drawn finer: edges, pictures and letters are smoothed.</summary>
        public bool HasSmoothPictures { get; set; }

        /// <summary>
        /// Whether each frame waits for the screen (V-sync). It changes nothing of the game, and is on from the start.
        /// </summary>
        public bool WaitsForScreen { get; set; } = true;
    }
}

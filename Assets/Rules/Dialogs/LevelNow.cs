namespace Overdue.Dialogs
{
    /// <summary>What the dialogs know of the level beside the records of the story.</summary>
    internal sealed class LevelNow
    {
        /// <summary>The name with which it was entered; empty before the first one.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Whether one was entered that has not been left.</summary>
        public bool IsEntered { get; set; }

        /// <summary>The number of the entity that the player pointed at last; 0 for none.</summary>
        public int PointedAt { get; set; }
    }
}

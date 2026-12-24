namespace Overdue.Levels
{
    /// <summary>What an entity looks like. Written by whoever changes it, read by who draws.</summary>
    public sealed class Look
    {
        /// <summary>The index of the map's body that it is, such as a door's; 0 for one that is none.</summary>
        public int Body { get; set; }

        /// <summary>Whether it is not drawn, as a trigger never is, or somebody who has left.</summary>
        public bool IsHidden { get; set; }
    }
}

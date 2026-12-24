namespace Overdue.Levels
{
    /// <summary>What of an entity is met by who runs into it.</summary>
    public enum Stops
    {
        /// <summary>Nothing: it can be walked through, and nobody touches it.</summary>
        Nothing,

        /// <summary>It stops nobody, but who is in its box touches it, such as a trigger.</summary>
        Zone,

        /// <summary>Its box, which never turns with it, such as a character's.</summary>
        Box,

        /// <summary>The solids of the map's body that it is, which turn with it, such as a door's.</summary>
        Body,
    }
}

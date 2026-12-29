namespace Overdue.Scenes
{
    /// <summary>
    /// Says which scenes count as played in open space (<see cref="Showing.Eye.IsInSpace"/>). The game's data does not
    /// tell, and neither does the sky, as stars can be painted on walls. It is the opening alone: all others with space
    /// in them are partly inside of something, where a wide window would cut off heads and rooms.
    /// </summary>
    internal static class SpaceScenes
    {
        private const string OPENING = "sphere_intro";

        /// <param name="script">The name of a script as it was asked for.</param>
        public static bool Has(string script) => Finder.IsSame(script, OPENING);
    }
}

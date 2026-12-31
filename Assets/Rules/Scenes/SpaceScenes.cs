namespace Overdue.Scenes
{
    /// <summary>
    /// Says which scenes count as played in open space (<see cref="Showing.Eye.IsInSpace"/>). The game's data does not
    /// tell, and neither does the sky, as stars can be painted on walls. It is the opening, and the ride of the
    /// shuttle: that one is partly inside of something, but a wide window would show where the city and the dock end
    /// at its sides. All others with space in them are partly inside too, where this would cut off heads and rooms.
    /// </summary>
    internal static class SpaceScenes
    {
        private const string OPENING = "sphere_intro";
        private const string SHUTTLE_RIDE = "sphere3_2_ss";

        /// <param name="script">The name of a script as it was asked for.</param>
        public static bool Has(string script) =>
            Finder.IsSame(script, OPENING) || Finder.IsSame(script, SHUTTLE_RIDE);
    }
}

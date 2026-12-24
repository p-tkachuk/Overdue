namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The queues of Unity in which the level is drawn, one after the other. What other parts draw lies between them:
    /// their solid things are in 2460 and their glass and smoke in 3000. Up to 2500 the nearest is seen, and above that
    /// Unity sorts by the distance.
    /// </summary>
    internal static class DrawingOrder
    {
        public const int WORLD = 2000;

        public const int SKY = 2100;

        /// <summary>For the bodies that are not the world, which are seen before the sky however far away.</summary>
        public const int BODIES = 2200;

        /// <summary>The same as that of other parts, so that they are sorted together.</summary>
        public const int SEEN_THROUGH = 3000;

        public const int FOG_BODIES = 3100;
    }
}

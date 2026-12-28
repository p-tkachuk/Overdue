namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The queues of Unity in which the level is drawn, one after the other. What other parts draw lies between them:
    /// their solid things are in 2460 and their glass and smoke in 3000. Up to 2500 the nearest is seen, and above that
    /// Unity sorts by the distance.
    /// </summary>
    /// <remarks>
    /// Before it goes by the queue Unity goes by the sorting order of a renderer, up to 2500 and above that. It is 0
    /// for all that is not told of here.
    /// </remarks>
    internal static class DrawingOrder
    {
        public const int WORLD = 2000;

        public const int SKY = 2100;

        /// <summary>For the patches that are not sorted by how far they are.</summary>
        public const int PATCHES = 2150;

        /// <summary>For the bodies that are not the world, which are seen before the sky however far away.</summary>
        public const int BODIES = 2200;

        /// <summary>
        /// For what is solid of people and things, and then the squares and the cubes of four dimensions. The same as
        /// that of other parts. Within it they come in an order of their own, and not the nearest first.
        /// </summary>
        public const int THINGS = 2460;

        /// <summary>The same as that of other parts, so that they are sorted together.</summary>
        public const int SEEN_THROUGH = 3000;

        public const int FOG_BODIES = 3100;

        /// <summary>For the trail of the floating pointer.</summary>
        public const int TRAIL = 3200;

        /// <summary>
        /// The sorting order of the world, but for its glass, and of the sky: what has to be there before the first
        /// patch.
        /// </summary>
        public const int BEFORE_PATCHES = short.MinValue;

        /// <summary>
        /// The sorting orders of the patches in <see cref="PATCHES"/>. After them come the bodies, which have 0.
        /// </summary>
        public const int FIRST_PATCH = BEFORE_PATCHES + 1;

        public const int LAST_PATCH = -1;

        /// <summary>The sorting order of the first thing in <see cref="THINGS"/>.</summary>
        public const int FIRST_THING = 1;
    }
}

namespace Overdue.Saves
{
    /// <summary>What the blocks of a save are, by the numbers in their heads.</summary>
    internal static class BlockKinds
    {
        private const uint ENGINE = 0;
        private const uint GAME = 1;
        private const uint WALKS = 772845304;
        private const uint MUSICS = 1228461089;
        private const uint SCENES = 92939792;
        private const uint VIEW = 73834835;

        // What is gone from a map, and what happens when two meet.
        private const uint FIRST_OF_STORY = 7;
        private const uint LAST_OF_STORY = 9;

        /// <summary>The name of the map and how its lamps shine, see <see cref="SavedLamps"/>.</summary>
        public static readonly (uint, uint) LAMPS = (ENGINE, 0);

        /// <summary>See <see cref="SavedEntity"/>.</summary>
        public static readonly (uint, uint) ENTITY = (GAME, 1);

        /// <summary>How long the level has been running.</summary>
        public static readonly (uint, uint) TIME = (GAME, 3);

        /// <summary>The number that stands for what the map writes, see <see cref="MapNumber"/>.</summary>
        public static readonly (uint, uint) MAP_NUMBER = (GAME, 6);

        /// <summary>The corners of paths, see <see cref="SavedCorners"/>.</summary>
        public static readonly (uint, uint) CORNERS = (WALKS, 0);

        /// <summary>How the entity walks whose block stands right before, see <see cref="SavedWalk"/>.</summary>
        public static readonly (uint, uint) WALK = (WALKS, 1);

        /// <summary>The text that names the music that plays.</summary>
        public static readonly (uint, uint) MUSIC = (MUSICS, 0);

        /// <summary>
        /// Whether a block that is no entity's is about the level, and not about the story. Of what nobody knows it is
        /// taken that it is about the story.
        /// </summary>
        public static bool IsOfLevel(in Block block) => block.Module switch
        {
            GAME => block.Kind < FIRST_OF_STORY || block.Kind > LAST_OF_STORY,
            ENGINE => true,
            WALKS => true,
            MUSICS => true,
            SCENES => true,
            VIEW => true,
            _ => false,
        };
    }
}

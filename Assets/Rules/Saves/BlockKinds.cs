namespace Overdue.Saves
{
    /// <summary>What the blocks of a save are, by the numbers in their heads.</summary>
    internal static class BlockKinds
    {
        // The modules.
        public const uint ENGINE = 0;
        public const uint GAME = 1;
        public const uint WALKS = 772845304;
        public const uint MUSICS = 1228461089;
        public const uint SCENES = 92939792;
        public const uint VIEW = 73834835;
        public const uint PARTY = 1242942782;
        public const uint WINDOWS = 1253;

        // What is gone from a map, and what happens when two meet.
        private const uint FIRST_OF_STORY = 7;
        private const uint LAST_OF_STORY = 9;

        /// <summary>The name of the map, its sounds and how its lamps shine, see <see cref="SavedTexts"/>.</summary>
        public static readonly (uint, uint) TEXTS = (ENGINE, 0);

        /// <summary>What the keys do, see <see cref="SavedKeys"/>.</summary>
        public static readonly (uint, uint) KEYS = (ENGINE, 1);

        /// <summary>A whole number: the first program looks at no entity that has this one, or a higher one.</summary>
        public static readonly (uint, uint) END_OF_ENTITIES = (GAME, 0);

        /// <summary>See <see cref="SavedEntity"/>.</summary>
        public static readonly (uint, uint) ENTITY = (GAME, 1);

        /// <summary>About the one whom the player leads, see <see cref="LeaderWriter"/>.</summary>
        public static readonly (uint, uint) LEADER = (GAME, 2);

        /// <summary>How long the level has been running.</summary>
        public static readonly (uint, uint) TIME = (GAME, 3);

        /// <summary>
        /// A save that has the first of these and not the second is an older one, see <see cref="Deeds"/>.
        /// </summary>
        public static readonly (uint, uint) OLDER_DEEDS = (GAME, 5);
        public static readonly (uint, uint) DEEDS = (GAME, 11);

        /// <summary>The number that stands for what the map writes, see <see cref="MapNumber"/>.</summary>
        public static readonly (uint, uint) MAP_NUMBER = (GAME, 6);

        /// <summary>What happens when two meet. A level that was just entered has nothing there.</summary>
        public static readonly (uint, uint) MEETINGS = (GAME, 8);

        /// <summary>What streams out of entities, such as smoke, see <see cref="SavedPlumes"/>.</summary>
        public static readonly (uint, uint) PLUMES = (GAME, 10);

        /// <summary>The corners of paths, see <see cref="SavedCorners"/>.</summary>
        public static readonly (uint, uint) CORNERS = (WALKS, 0);

        /// <summary>How the entity walks whose block stands right before, see <see cref="SavedWalk"/>.</summary>
        public static readonly (uint, uint) WALK = (WALKS, 1);

        /// <summary>The text that names the music that plays, see <see cref="SavedMusic"/>.</summary>
        public static readonly (uint, uint) MUSIC = (MUSICS, 0);

        /// <summary>How the camera looks, see <see cref="EnteredCamera"/>, and another one that says nothing.</summary>
        public static readonly (uint, uint) CAMERA = (VIEW, 0);
        public static readonly (uint, uint) BEHIND_CAMERA = (VIEW, 1);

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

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
        public const uint DIALOGS = 1253;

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

        /// <summary>What does not come back when its map is entered again, see <see cref="GonePart"/>.</summary>
        public static readonly (uint, uint) GONE = (GAME, 7);

        /// <summary>
        /// The pairs of classes for whose meeting a dialog has named an entry: how many there are, see
        /// <see cref="PairCountPart"/>, and their names, see <see cref="PairNamesPart"/>.
        /// </summary>
        public static readonly (uint, uint) PAIRS = (GAME, 8);
        public static readonly (uint, uint) NAMES_OF_PAIRS = (GAME, 9);

        /// <summary>What streams out of entities, such as smoke, see <see cref="SavedPlumes"/>.</summary>
        public static readonly (uint, uint) PLUMES = (GAME, 10);

        /// <summary>The corners of paths, see <see cref="SavedCorners"/>.</summary>
        public static readonly (uint, uint) CORNERS = (WALKS, 0);

        /// <summary>How the entity walks whose block stands right before, see <see cref="SavedWalk"/>.</summary>
        public static readonly (uint, uint) WALK = (WALKS, 1);

        /// <summary>The text that names the music that plays, see <see cref="SavedMusic"/>.</summary>
        public static readonly (uint, uint) MUSIC = (MUSICS, 0);

        /// <summary>The bugs for MysTech devices, see <see cref="BugsPart"/>.</summary>
        public static readonly (uint, uint) BUGS = (PARTY, 654324);

        /// <summary>
        /// Who is in the party and who is not, its things, battles and quests, see <see cref="PartyPart"/>.
        /// </summary>
        public static readonly (uint, uint) MEMBERS = (PARTY, 654321);

        /// <summary>The shops that dialogs have made, see <see cref="ShopsPart"/>.</summary>
        public static readonly (uint, uint) SHOPS = (PARTY, 654323);

        /// <summary>
        /// The parties that wait while another one is played, see <see cref="WaitingPart"/>. There is none mostly.
        /// </summary>
        public static readonly (uint, uint) WAITING = (PARTY, 654325);

        /// <summary>One of nine blocks about what experience is worth, see <see cref="WorthPart"/>.</summary>
        public static readonly (uint, uint) WORTH = (PARTY, 654326);

        /// <summary>The numbers in which the dialogs remember the story, see <see cref="NumbersPart"/>.</summary>
        public static readonly (uint, uint) NUMBERS = (DIALOGS, 1);

        /// <summary>One of their texts, see <see cref="TextsPart"/>.</summary>
        public static readonly (uint, uint) TEXT_OF_DIALOGS = (DIALOGS, 3);

        /// <summary>Their arrays, the four long ones and the others, see <see cref="ArraysPart"/>.</summary>
        public static readonly (uint, uint) LONG_ARRAYS = (DIALOGS, 9);
        public static readonly (uint, uint) SHORT_ARRAYS = (DIALOGS, 10);

        /// <summary>The open windows, see <see cref="WindowsPart"/>, and when, see <see cref="OpenedPart"/>.</summary>
        public static readonly (uint, uint) WINDOWS = (DIALOGS, 7);
        public static readonly (uint, uint) WINDOWS_OPENED = (DIALOGS, 12);

        /// <summary>When the level was entered, see <see cref="LevelEnteredPart"/>.</summary>
        public static readonly (uint, uint) LEVEL_ENTERED = (DIALOGS, 11);

        /// <summary>A file of dialogs that is open, see <see cref="FilesPart"/>.</summary>
        public static readonly (uint, uint) FILE_OF_DIALOGS = (DIALOGS, 13);

        /// <summary>
        /// The scenes that play by themselves, as the first program writes them. Nobody reads it here; a level that
        /// comes from no save gets one that says there are none, see <see cref="EnteredLevel"/>.
        /// </summary>
        public static readonly (uint, uint) SCENES_BY_THEMSELVES = (SCENES, 0);

        /// <summary>The scenes that play beside the game, see <see cref="SavedScenes"/>.</summary>
        public static readonly (uint, uint) AMBIENT_SCENES = (DIALOGS, 5);

        /// <summary>
        /// How the camera looks, see <see cref="SavedView"/>, and by how many degrees the leader is drawn turned away
        /// from the way it looks: a number.
        /// </summary>
        public static readonly (uint, uint) CAMERA = (VIEW, 0);
        public static readonly (uint, uint) BEHIND_CAMERA = (VIEW, 1);

        /// <summary>
        /// Whether a block that is no entity's and has no record is about the level, and not about the story. Of what
        /// nobody knows it is taken that it is about the story.
        /// </summary>
        public static bool IsOfLevel(in Block block) => block.Module switch
        {
            GAME => true,
            ENGINE => true,
            WALKS => true,
            MUSICS => true,
            SCENES => true,
            VIEW => true,
            _ => false,
        };

        /// <summary>
        /// Whether a block of a story is in the save of a story alone too: all of the party and of the dialogs, but for
        /// what the level that is left has open.
        /// </summary>
        public static bool GoesAlone(in Block block) =>
            (block.Module == PARTY || block.Module == DIALOGS) && !block.Is(WINDOWS) && !block.Is(WINDOWS_OPENED)
            && !block.Is(FILE_OF_DIALOGS) && !block.Is(AMBIENT_SCENES);
    }
}

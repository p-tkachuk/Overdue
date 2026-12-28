namespace Overdue.Screens
{
    /// <summary>The paths of the pictures of which the page of the party is made.</summary>
    internal static class PartyPictures
    {
        /// <summary>What lies behind a hexagon, and behind the chosen one.</summary>
        public const string BACK = FOLDER + "hexbkgrnd" + END, CHOSEN_BACK = FOLDER + "hexbkghi" + END;

        /// <summary>The hexagon of the party.</summary>
        public const string PARTY = FOLDER + "hexpartypln" + END, BRIGHT_PARTY = FOLDER + "hexpartyhi" + END;

        /// <summary>The face where nobody is.</summary>
        public const string NO_FACE = FOLDER + "blank" + END;

        /// <summary>The buttons that look like a bar.</summary>
        public const string BAR = FOLDER + "bar" + END, BRIGHT_BAR = FOLDER + "barmo" + END;
        public const string DIM_BAR = FOLDER + "bardk" + END, PRESSED_BAR = FOLDER + "barhi" + END;

        private const string FOLDER = "graphics/interface/fatstat/fs_", END = ".tga";
        private const string SLOTS = "graphics/interface/status/status_";

        /// <summary>The hexagon of somebody in the party, by its colour.</summary>
        public static string Hexagon(string color) => FOLDER + color + END;

        /// <summary>That of somebody who is not in it, and where nobody is.</summary>
        public static string DimHexagon(string color) => $"{FOLDER}{color}dim{END}";

        public static string BrightHexagon(string color) => $"{FOLDER}{color}hi{END}";

        /// <summary>The face of somebody in the party.</summary>
        public static string Face(string face) => $"{FOLDER}{face}norm{END}";

        /// <summary>The face of somebody who is not in it.</summary>
        public static string DimFace(string face) => $"{FOLDER}{face}dim{END}";

        /// <summary>The picture of a slot, by the word for its kind.</summary>
        public static string Slot(string word) => SLOTS + word + END;

        public static string BrightSlot(string word) => $"{SLOTS}{word}_hi{END}";
    }
}

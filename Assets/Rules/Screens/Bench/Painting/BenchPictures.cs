namespace Overdue.Screens
{
    /// <summary>The paths of the pictures of which the bench is made.</summary>
    internal static class BenchPictures
    {
        /// <summary>What lies behind the device, in two halves.</summary>
        public const string UPPER_BACK = FOLDER + "fs_bug_top" + END, LOWER_BACK = FOLDER + "fs_bug_bot" + END;

        /// <summary>A bug that is free, and what is shown of one that is in use.</summary>
        public const string FREE_BUG = FOLDER + "fs_bug_in_box" + END, USED_BUG = FOLDER + "fs_bug_in_use" + END;

        /// <summary>The frame of a bug that is chosen.</summary>
        public const string FRAME = FOLDER + "fs_bug_in_box_sel" + END;

        /// <summary>The dot of a node, and what is under it when a bug sits on that node.</summary>
        public const string DOT = FOLDER + "fs_bug_node_empty" + END, FILLED_DOT = FOLDER + "fs_bug_node_full" + END;

        /// <summary>A seat of a device, and what is around the one that has the keys.</summary>
        public const string SEAT = FOLDER + "fs_bug_host_outline" + END;
        public const string SEAT_WITH_KEYS = FOLDER + "fs_bug_host_select" + END;

        /// <summary>What a bug on a seat is plugged into.</summary>
        public const string PLUG = FOLDER + "fs_nipple1" + END;

        /// <summary>A bug on a seat.</summary>
        public const string SEATED_BUG = FOLDER + "fs_bug_frame2_bw" + END;

        /// <summary>The two pictures of a bug in the player's hand, which struggles.</summary>
        public const string FIRST_HAND = FOLDER + "fs_bug_frame1" + END, SECOND_HAND = FOLDER + "fs_bug_frame2" + END;

        /// <summary>The flash of a seat that was filled just now.</summary>
        public const string FLASH = FIRST_HAND;

        /// <summary>What lies at the lower left, over the foot of the menu.</summary>
        public const string FOOT = FOLDER + "fs_newbotum" + END;

        private const string FOLDER = "graphics/interface/fatstat/", END = ".tga";

        /// <summary>The picture of one of the lines between the nodes of a bug.</summary>
        public static string OfLine(int number) => $"{FOLDER}fs_bug_connect_{number}{END}";
    }
}

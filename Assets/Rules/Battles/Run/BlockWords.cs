namespace Overdue.Battles
{
    /// <summary>The words of a layout's blocks that the course of a battle goes by.</summary>
    internal static class BlockWords
    {
        /// <summary>Entries of the arena, in the order in which their time comes.</summary>
        public const string INTRO = "event_globalintroboth";

        public const string SEQUENCE = "sequence";
        public const string FIGHT_BEGINS = "event_globalbattlestart";
        public const string BATTLE_CLOSES = "event_globalbattleclose";
        public const string WON = "event_globalwin";

        /// <summary>The entry of a battle that goes on in the story when it is lost.</summary>
        public const string LOST_ON_PURPOSE = "gameover_sequence";

        /// <summary>What else the arena says.</summary>
        public const string BOSSES = "bosses";

        public const string MUSIC = "music";
        public const string REPEATED = "repeat";

        /// <summary>The entry that any block can have for the end of the opening.</summary>
        public const string STARTS = "event_start";

        /// <summary>Entries of a spot, for who comes to it.</summary>
        public const string PARTY_ARRIVES = "event_partyarrive";

        public const string OTHER_ARRIVES = "event_monsterarrive";

        /// <summary>The name of a spot, and the word by which a fighter's block names his.</summary>
        public const string SPOT_NAME = "message";

        public const string SPOT_OF_FIGHTER = "targetname";

        /// <summary>For whom of the party a spot is kept, and for whom else.</summary>
        public const string KEPT_FOR = "main_target";

        public const string ALSO_KEPT_FOR = "aux_target";

        /// <summary>Whether a block has a word, whatever its value.</summary>
        public static bool Has(Block block, string key) => block.Words.ContainsKey(key);
    }
}

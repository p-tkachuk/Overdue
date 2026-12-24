using Overdue.Parties;

namespace Overdue.Shops
{
    /// <summary>The keys of the game's records that this part goes by.</summary>
    internal static class RecordWords
    {
        /// <summary>What the player reads about a quest or a thing.</summary>
        public const string DESCRIPTION = "desc";

        public const string AREA = "area";

        /// <summary>The area of the goals that belong to none in particular.</summary>
        public const string AREA_GENERAL = "general";

        /// <summary>The quest that a quest is a part of.</summary>
        public const string PARENT = "quest_parent";

        /// <summary>The quests that are given together with a quest.</summary>
        public const string GIVEN_WITH = "sub_quest";

        /// <summary>How much of a level's experience a quest or a monster gives.</summary>
        public const string SHARES = "xp_shares";

        public const string MASTER_LEVEL = "masterlevel";

        public const string LEVELS = "xp_levels";

        public const string BATTLES_PART = "xp_battles";

        /// <summary>The beginning of the keys of a list. The number of a line stands behind it.</summary>
        public const string MONSTER = "monster_";

        /// <inheritdoc cref="MONSTER"/>
        public const string QUEST = "quest_";

        /// <summary>What a thing costs.</summary>
        public const string BUYING_PRICE = "buy_value";

        /// <summary>What a thing brings.</summary>
        public const string SELLING_PRICE = "sell_value";

        /// <summary>What stands between the parts of a value that is a list.</summary>
        public const char BETWEEN = ';';

        /// <summary>Whether a record says anything for a key. An empty text says nothing.</summary>
        public static bool Says(this GameRecord record, string key) => record.Text(key).Length > 0;
    }
}

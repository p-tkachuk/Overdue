namespace Overdue.Parties
{
    /// <summary>The keys of the data's records that the rules go by, and the words that some of them have.</summary>
    internal static class RecordWords
    {
        /// <summary>A record that has it is a character.</summary>
        public const string CLASS = "classname";

        public const string TYPE = "type";
        public const string TYPE_WEAPON = "weapon";
        public const string TYPE_MYSTECH = "mystech";
        public const string TYPE_SHIELD = "shield";
        public const string TYPE_AUX = "aux";

        /// <summary>What is used up, as food is.</summary>
        public const string TYPE_ITEM = "item";

        /// <summary>The only character who can wear it.</summary>
        public const string USABLE_BY = "usable_by";

        /// <summary>The character who alone can learn a skill or read a book.</summary>
        public const string OWNER = "owner";

        /// <summary>The name that the player sees, where it is not the record's.</summary>
        public const string SHOWN_NAME = "host_name";

        /// <summary>What it does to who wears or uses it.</summary>
        public const string EFFECT = "effect";

        /// <summary>What a weapon does to who is hit.</summary>
        public const string DAMAGE = "damage";

        public const string RANGE_DAMAGE = "range_damage";

        /// <summary>The NRG in a new shield cell.</summary>
        public const string CHARGE = "current_nrg";

        /// <summary>The most NRG that a shield cell gives at once.</summary>
        public const string NRG_AT_ONCE = "max_nrg";

        /// <summary>What a battle skill is paid with.</summary>
        public const string BOUGE_COST = "bouge_cost";

        public const string USE_TARGET = "use_target";
        public const string TARGET_MONSTER = "monster";
        public const string USE_CONTEXT = "use_context";
        public const string CONTEXT_BATTLE = "battle";

        /// <summary>The entry of a dialog that runs when it is used.</summary>
        public const string USE_SEQUENCE = "use_sequence";

        /// <summary>Whether a record says something under a key. An empty text says nothing.</summary>
        public static bool Says(this GameRecord record, string key) => record.Text(key).Length > 0;
    }
}

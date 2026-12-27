namespace Overdue.Battles
{
    /// <summary>Reads the word of a move of tactics that says at whom or what it is aimed.</summary>
    internal static class TacticsAimReader
    {
        private const string HIMSELF = "sl";

        /// <summary>How many letters say which enemies are meant. Those behind them say which one of these.</summary>
        private const int ENEMIES_LENGTH = 2;

        private const char BLOCK_START = '&';
        private const char VALUE_START = '=';
        private const char VALUE_MARK = '%';

        /// <returns>Null when the word is no aim.</returns>
        public static Aim? Read(string word)
        {
            if (word.Length < ENEMIES_LENGTH)
            {
                return null;
            }

            return word[0] == BLOCK_START ? ReadBlock(word) : ReadSomebody(word.ToLowerInvariant());
        }

        /// <summary>"&amp;uid=%74" is the block with 74 under "uid".</summary>
        private static Aim? ReadBlock(string word)
        {
            int sign = word.IndexOf(VALUE_START);
            bool hasKey = sign > 1;
            if (!hasKey)
            {
                return null;
            }

            string value = word.Substring(sign + 1);
            return new Aim(
                AimKind.Block, key: word.Substring(1, sign - 1),
                value: value.StartsWith(VALUE_MARK) ? value.Substring(1) : value);
        }

        private static Aim? ReadSomebody(string word)
        {
            if (word == HIMSELF)
            {
                return new Aim(AimKind.Himself);
            }

            AimKind? kind = word.Substring(0, ENEMIES_LENGTH) switch
            {
                "ne" => AimKind.NearestEnemy,
                "ae" => AimKind.EnemyBeside,
                "*e" => AimKind.AnyEnemy,
                _ => null,
            };
            AimChoice? choice = word.Substring(ENEMIES_LENGTH) switch
            {
                "" => AimChoice.Any,
                "lohp" => AimChoice.LeastHealth,
                "hihp" => AimChoice.MostHealth,
                _ => null,
            };
            return kind.HasValue && choice.HasValue ? new Aim(kind.Value, choice.Value) : (Aim?)null;
        }
    }
}

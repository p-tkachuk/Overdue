using System;
using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Reads the conditions of a rule of tactics.</summary>
    internal static class TacticsConditionReader
    {
        private const string ANY_IS_ENOUGH = "<OR>";
        private const string VARIABLE_START = "gamevar:";
        private const char CONDITION_END = ',';
        private const char SHARE_SIGN = '%';

        /// <summary>Takes all in front of the brace with which the rule goes on.</summary>
        /// <exception cref="System.IO.InvalidDataException">One is broken, or there is none.</exception>
        public static IReadOnlyList<Condition> Read(BattleFileText text, out bool isAnyEnough)
        {
            text.SkipBlanks();
            isAnyEnough = text.TryTake(ANY_IS_ENOUGH);
            var conditions = new List<Condition>();
            do
            {
                conditions.Add(ReadCondition(text));

                // The game passes over the rest, even where it looks like another condition behind an <OR>.
                text.TakeUntil(IsConditionEnd);
            }
            while (text.TryTake(CONDITION_END));

            return conditions;
        }

        private static Condition ReadCondition(BattleFileText text)
        {
            text.SkipBlanks();
            string name = text.TakeUntil(letter => BattleFileText.IsBlank(letter) || IsConditionEnd(letter));
            Topic topic = TopicOf(name) ?? throw text.Broken($"there is no condition \"{name}\"");
            if (topic == Topic.Always || topic == Topic.IsSeen)
            {
                return new Condition(topic, default, 0, null);
            }

            text.SkipBlanks();
            Comparison comparison = TakeSign(text) ?? throw text.Broken($"the condition \"{name}\" has no sign");
            text.SkipBlanks();
            if (!text.TryTakeNumber(out int number))
            {
                throw text.Broken($"the condition \"{name}\" has no number");
            }

            if (topic == Topic.Health && text.IsAt(SHARE_SIGN))
            {
                topic = Topic.HealthShare;
            }

            string variable = topic == Topic.Variable ? name.Substring(VARIABLE_START.Length) : null;
            return new Condition(topic, comparison, number, variable);
        }

        private static bool IsConditionEnd(char letter) => letter == CONDITION_END || letter == '{' || letter == '}';

        /// <summary>Health is told from its share only by what stands behind the number.</summary>
        private static Topic? TopicOf(string name)
        {
            if (name.Length > VARIABLE_START.Length
                && name.StartsWith(VARIABLE_START, StringComparison.OrdinalIgnoreCase))
            {
                return Topic.Variable;
            }

            return name.ToLowerInvariant() switch
            {
                "default" => Topic.Always,
                "sl.hp" => Topic.Health,
                "sl.naden" => Topic.EnemiesBeside,
                "sl.nen" => Topic.Enemies,
                "sl.nal" => Topic.Friends,
                "sl.isvisible" => Topic.IsSeen,
                _ => null,
            };
        }

        private static Comparison? TakeSign(BattleFileText text) =>
            text.TryTake('<') ? Comparison.Less
            : text.TryTake('=') ? Comparison.Equal
            : text.TryTake('>') ? Comparison.More
            : text.TryTake('!') ? Comparison.Unequal
            : (Comparison?)null;
    }
}

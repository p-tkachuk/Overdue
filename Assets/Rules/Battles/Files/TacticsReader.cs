using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>Reads tactics: which rules there are, and what stands inside which.</summary>
    internal static class TacticsReader
    {
        private const char COMMENT = '#';
        private const char RULE_START = '{';
        private const char RULE_END = '}';

        /// <summary>Far more than any file has. Keeps a broken one from filling the stack.</summary>
        private const int MOST_DEPTH = 100;

        /// <exception cref="System.IO.InvalidDataException">The tactics are broken.</exception>
        public static Tactics Read(string file)
        {
            var text = new BattleFileText(WithoutComments(file));
            var rules = new List<Rule>();
            for (text.SkipBlanks(); !text.IsAtEnd; text.SkipBlanks())
            {
                rules.Add(ReadRule(text, 1));
            }

            return new Tactics(rules);
        }

        private static string WithoutComments(string file) =>
            string.Join("\n", file.Split('\n').Select(line => line.Split(COMMENT)[0]));

        private static Rule ReadRule(BattleFileText text, int depth)
        {
            if (depth > MOST_DEPTH)
            {
                throw text.Broken("too many rules stand inside each other");
            }

            IReadOnlyList<Condition> conditions = TacticsConditionReader.Read(text, out bool isAnyEnough);
            if (!text.TryTake(RULE_START))
            {
                throw text.Broken($"a rule has no {RULE_START}");
            }

            var moves = new List<Move>();
            var inner = new List<Rule>();
            text.SkipBlanks();
            bool hasMoves = TacticsMoveReader.IsAtMove(text);
            for (; !text.TryTake(RULE_END); text.SkipBlanks())
            {
                if (text.IsAtEnd)
                {
                    throw text.Broken("a rule has no end");
                }

                if (hasMoves)
                {
                    moves.Add(TacticsMoveReader.Read(text));
                }
                else
                {
                    inner.Add(ReadRule(text, depth + 1));
                }
            }

            return new Rule(conditions, isAnyEnough, moves, inner);
        }
    }
}

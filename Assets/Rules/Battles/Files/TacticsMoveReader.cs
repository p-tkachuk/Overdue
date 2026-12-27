using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Reads a move of tactics, with its share.</summary>
    internal static class TacticsMoveReader
    {
        private const char MOVE_START = '(';
        private const char MOVE_END = ')';
        private const char SHARE_END = ':';

        /// <summary>Whether a move comes next, and not a rule.</summary>
        public static bool IsAtMove(BattleFileText text) => text.IsAt(MOVE_START) || text.IsAtDigit;

        /// <exception cref="System.IO.InvalidDataException">The move is broken, or something else comes next.</exception>
        public static Move Read(BattleFileText text)
        {
            int share = ReadShare(text);
            if (!text.TryTake(MOVE_START))
            {
                throw text.Broken("something stands where a move has to be");
            }

            var words = new Queue<string>(ReadWords(text));
            if (!words.TryDequeue(out string name))
            {
                throw text.Broken("a move has no word");
            }

            MoveKind kind = KindOf(name) ?? throw text.Broken($"there is no move \"{name}\"");
            Aim aim = default;
            if (HasAim(kind))
            {
                if (!words.TryDequeue(out string aimWord))
                {
                    throw text.Broken($"the move \"{name}\" has no aim");
                }

                aim = TacticsAimReader.Read(aimWord) ?? throw text.Broken($"there is no aim \"{aimWord}\"");
            }

            return new Move(kind, share, aim, words.ToArray());
        }

        private static int ReadShare(BattleFileText text)
        {
            if (!text.IsAtDigit)
            {
                return 0;
            }

            if (!text.TryTakeNumber(out int share) || !text.TryTake(SHARE_END))
            {
                throw text.Broken("a move has a wrong share");
            }

            text.SkipBlanks();
            return share;
        }

        /// <summary>Takes the rest of a move, with its end, which is on the same line.</summary>
        private static List<string> ReadWords(BattleFileText text)
        {
            var words = new List<string>();
            for (text.SkipBlanksInLine(); !text.TryTake(MOVE_END); text.SkipBlanksInLine())
            {
                if (text.IsAtLineEnd)
                {
                    throw text.Broken($"a move has no {MOVE_END}");
                }

                words.Add(text.TryTakeQuoted(out string quoted)
                    ? quoted
                    : text.TakeUntil(letter => BattleFileText.IsBlank(letter) || letter == MOVE_END));
            }

            return words;
        }

        private static MoveKind? KindOf(string word) => word.ToLowerInvariant() switch
        {
            "pass" => MoveKind.Pass,
            "beat" => MoveKind.Beat,
            "range" => MoveKind.Shoot,
            "attack" => MoveKind.Attack,
            "moverandom" => MoveKind.Wander,
            "moveto" => MoveKind.Approach,
            "spawn" => MoveKind.Bring,
            "effect" => MoveKind.Affect,
            "invoke" => MoveKind.Invoke,
            "gamevar" => MoveKind.SetNumber,
            "gamestring" => MoveKind.SetText,
            "again" => MoveKind.GoAgain,
            "hide" => MoveKind.Hide,
            _ => null,
        };

        private static bool HasAim(MoveKind kind) =>
            kind is MoveKind.Beat or MoveKind.Shoot or MoveKind.Attack or MoveKind.Approach or MoveKind.Affect;
    }
}

using System;
using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has the door of a tower ask for the quest that is done when the tasks before it are, and not for one that is
    /// done only when nobody can go there any more.
    /// </summary>
    internal static class TowerDoorMend
    {
        private const string FILE = "hephtower1";
        private const int DOOR = 728701;

        private const string ASKS = "is_quest_done \"Follow Abbot\" @fabbot";
        private const string SHOULD_ASK = "is_quest_done \"Finish Tower Tasks\" @fabbot";

        // The names in its condition: how far the quest is, and whether somebody was seen.
        private const string QUEST = "@fabbot";
        private const string SEEN = "@see_mysterium";

        /// <param name="name">That of the file.</param>
        /// <param name="read">
        /// All that was read from it. Nothing changes if the door is not just as it is known.
        /// </param>
        public static void Apply(string name, List<Entry> read)
        {
            int index = string.Equals(name, FILE, StringComparison.OrdinalIgnoreCase)
                ? read.FindIndex(one => one.Number == DOOR) : -1;
            if (index < 0 || !(read[index] is SwitchEntry door) || door.Commands.Count < 2)
            {
                return;
            }

            var commands = new List<SwitchCommand>(door.Commands);
            SwitchCommand line = commands[0];
            SwitchCommand condition = commands[1];
            if (line.Kind == CommandKind.Line && line.Text == ASKS
                && condition.Kind == CommandKind.If && IsAsKnown(condition.Expression))
            {
                commands[0] = line.With(SHOULD_ASK, line.Expression);
                commands[1] = condition.With(
                    condition.Text, new Sum(Operator.NotMore, new NumberName(QUEST), new NumberOperand(1)));
                read[index] = new SwitchEntry(DOOR, commands);
            }
        }

        private static bool IsAsKnown(Operand condition) =>
            condition is Sum both && both.Sign == Operator.And
            && Is(both.Left, QUEST, Operator.NotMore) && Is(both.Right, SEEN, Operator.NotEqual);

        // Both compare with the same number.
        private static bool Is(Operand operand, string name, Operator sign) =>
            operand is Sum sum && sum.Sign == sign && sum.Left is NumberName left && left.Name == name
            && sum.Right is NumberOperand right && right.Value == 2;
    }
}

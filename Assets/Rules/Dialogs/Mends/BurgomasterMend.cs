using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has a burgomaster who wants three photographs in any order say which of them he still needs, and closes the goal
    /// for the last with that one.
    /// </summary>
    internal static class BurgomasterMend
    {
        private const string FILE = "whitendon";
        private const string FENCE_SEEN = "WHITE_CLUE2_SEEN", ROOF_SEEN = "WHITE_CLUE3_SEEN";
        private const string GOAL = "Record Anything Unusual";

        // The entries by their banks and numbers: where he asks, and where the last photograph is taken. And the
        // third question as the file writes it.
        private const int HIS_BANK = 87, HIS_QUESTIONS = 101;
        private const string THIRD_QUESTION = "87:0127";
        private const int PHOTOGRAPHS = 171678, THE_LAST = 18;

        public static void Apply(MendedFile file)
        {
            if (!file.Is(FILE))
            {
                return;
            }

            // His second question holds for whoever has shown the first photograph, so he never comes to the third.
            file.Change(HIS_BANK, HIS_QUESTIONS, one => AsksThird(one)
                ? Just(one.With(one.Text, Is(FENCE_SEEN, Operator.Equal, 0))) : Just(one));
            file.Change(PHOTOGRAPHS, THE_LAST, one => one.Sets(ROOF_SEEN)
                ? new[] { one, Line($"complete_quest \"{GOAL}\"") } : Just(one));
        }

        private static bool AsksThird(SwitchCommand command) =>
            command.Kind == CommandKind.If && command.Held.Any(held => held.GoesTo(THIRD_QUESTION));
    }
}

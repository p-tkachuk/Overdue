using System.Collections.Generic;
using Overdue.Shops;

namespace Overdue.Screens
{
    /// <summary>Makes the texts of a list of goals.</summary>
    internal static class GoalLines
    {
        private const string RULE = "//-";

        // Before each goal, and what comes before that for each step that it is further in.
        private const string BULLET = " @ ";
        private const string STEP = "  ";

        /// <param name="hasParts">Whether what belongs to a goal is listed below it.</param>
        /// <returns>One for each goal, and a rule between those of the first level.</returns>
        public static IReadOnlyList<string> Of(IReadOnlyList<Goal> goals, bool hasParts)
        {
            var lines = new List<string>();
            for (int index = 0; index < goals.Count; index++)
            {
                if (index > 0)
                {
                    lines.Add(RULE);
                }

                Add(lines, goals[index], string.Empty, hasParts);
            }

            return lines;
        }

        private static void Add(List<string> lines, Goal goal, string before, bool hasParts)
        {
            // One that is done has no text, but there is something to do below it.
            if (goal.Text != null)
            {
                lines.Add(before + BULLET + goal.Text);
            }

            if (hasParts)
            {
                foreach (Goal part in goal.Parts)
                {
                    Add(lines, part, before + STEP, true);
                }
            }
        }
    }
}

using System;
using Overdue.Asking;

namespace Overdue.Orders
{
    /// <summary>Reads the numbers and compares the names of the commands on the story's records.</summary>
    internal static class StoryWords
    {
        private const double HALF = 0.5;

        /// <summary>The whole number that is nearest; a half goes up, also below 0.</summary>
        public static int Whole(this ICall call, int index)
        {
            double number = call.Number(index);
            double below = Math.Floor(number);
            return WholeNumber.Of(number - below >= HALF ? below + 1.0 : below);
        }

        /// <summary>Answers yes or no, as 1 or 0.</summary>
        public static void AnswerYes(this ICall call, int index, bool isYes) => call.Answer(index, isYes ? 1.0 : 0.0);

        /// <summary>Whether two names mean the same. Case does not count.</summary>
        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }
}

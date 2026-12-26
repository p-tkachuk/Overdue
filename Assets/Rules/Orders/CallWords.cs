using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>Reads the words of a command, and answers.</summary>
    internal static class CallWords
    {
        private const int NOBODY = -1;

        /// <summary>Three numbers in a row.</summary>
        public static Vector3 Three(this ICall call, int first) =>
            new Vector3((float)call.Number(first), (float)call.Number(first + 1), (float)call.Number(first + 2));

        /// <summary>Whether a number is there that is not 0.</summary>
        public static bool IsYes(this ICall call, int index) => call.Number(index) != 0.0;

        /// <summary>Answers three numbers into three words in a row.</summary>
        public static void AnswerThree(this ICall call, int first, Vector3 numbers)
        {
            call.Answer(first, numbers.X);
            call.Answer(first + 1, numbers.Y);
            call.Answer(first + 2, numbers.Z);
        }

        /// <summary>Answers somebody's number.</summary>
        /// <param name="who">Null for nobody.</param>
        public static void AnswerWho(this ICall call, int index, Entity who) =>
            call.Answer(index, who?.Number ?? NOBODY);
    }
}

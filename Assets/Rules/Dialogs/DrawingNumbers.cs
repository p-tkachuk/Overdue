using System;
using Overdue.Asking;

namespace Overdue.Dialogs
{
    /// <summary>Reads the numbers of commands that draw.</summary>
    internal static class DrawingNumbers
    {
        /// <summary>The whole number nearest to an argument, and of two that are as near the higher.</summary>
        public static int Whole(this ICall call, int index) => Dialogs.Whole.Nearest(call.Number(index));

        /// <summary>The same, held between two others.</summary>
        public static int Held(this ICall call, int index, int lowest, int highest) =>
            Math.Clamp(call.Whole(index), lowest, highest);
    }
}

using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>Reads arguments that name something by its number.</summary>
    internal static class WholeArgument
    {
        /// <summary>An argument as a whole number; a fraction is cut off.</summary>
        public static int Whole(this ICall call, int index) => (int)call.Number(index);
    }
}

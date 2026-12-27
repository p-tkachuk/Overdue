using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>The effects that a blow leaves on somebody. A strike does not bring them itself.</summary>
    internal static class BlowStatuses
    {
        private static readonly IReadOnlyList<string> ALL =
            new[] { "slow", "poison", "freeze", "burn", "bane", "winky", "nuts", "psyslave" };

        /// <param name="effect">The name of an effect, in small letters.</param>
        public static bool IsOne(string effect) => ALL.Contains(effect);
    }
}

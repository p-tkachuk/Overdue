using System.Collections.Generic;
using System.Linq;

namespace Overdue.Models
{
    /// <summary>Makes skins out of their passes.</summary>
    internal static class Skins
    {
        /// <param name="isSorted">
        /// Null when nothing says it. Then it is sorted if what is behind it is seen through all of its passes.
        /// </param>
        public static Skin Of(IReadOnlyList<Pass> passes, bool? isSorted = null) =>
            new Skin(passes, isSorted ?? passes.All(one => one.Blend != Blend.Covers));
    }
}

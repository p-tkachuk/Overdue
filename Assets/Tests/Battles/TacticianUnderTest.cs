using System;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class TacticianUnderTest
    {
        /// <param name="share">Null to draw moves with the same dice.</param>
        public static ITactician Make(
            IField field, Func<string, double> numbers, Dice dice, Func<float> share = null) =>
            new Tactician(field, numbers, dice, share ?? dice.Share);
    }
}

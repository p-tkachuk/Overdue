using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>What commands give the party, in words.</summary>
    internal static class Gifts
    {
        private const string BETWEEN = ", ";
        private const string MANY = "s";

        /// <summary>
        /// All that a row gives, those left out that hang on conditions: "HealGrease, 2 Tears"; null for nothing.
        /// </summary>
        public static string In(IEnumerable<SwitchCommand> row)
        {
            string[] all = row.Select(one => one.Gift()).Where(one => one.HasValue).Select(one => one.Value)
                .GroupBy(one => one.Thing).Select(same => InWords(same.Key, same.Sum(one => one.Count))).ToArray();
            return all.Length == 0 ? null : string.Join(BETWEEN, all);
        }

        /// <summary>The names of what a row gives, those left out that hang on conditions.</summary>
        public static string[] ThingsIn(IEnumerable<SwitchCommand> row) =>
            row.Select(one => one.Gift()).Where(one => one.HasValue).Select(one => one.Value.Thing).ToArray();

        private static string InWords(string thing, int count) =>
            count < 2 ? thing : $"{count} {thing}{(thing.EndsWith(MANY) ? string.Empty : MANY)}";
    }
}

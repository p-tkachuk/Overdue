using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Overdue.Menus
{
    /// <summary>How the comment of a saved game is read, and how times are written.</summary>
    internal static class GamesText
    {
        private const char BAR = '|', LINE_FEED = '\n';

        private static readonly char[] PARTINGS = { BAR, LINE_FEED };

        private const int MOST_LINES = 5;

        private const long SECOND = 1000, SECONDS_OF_MINUTE = 60;

        /// <summary>The first lines of a text that are not empty. Null has none.</summary>
        public static IReadOnlyList<string> Lines(string text) =>
            (text ?? string.Empty).Split(new[] { "\n", "\\n", "\\N" }, StringSplitOptions.RemoveEmptyEntries)
            .Take(MOST_LINES).ToArray();

        /// <summary>The name that a comment ends with; all of it when nothing parts it.</summary>
        public static string NameIn(string comment) => comment.Substring(PartingIn(comment) + 1);

        /// <summary>What stands before the name, in one line; all of the comment when nothing parts it.</summary>
        public static string BeforeName(string comment)
        {
            int parting = PartingIn(comment);
            string before = parting < 0 ? comment : comment.Substring(0, parting);
            return before.Replace(BAR, ' ').Replace(LINE_FEED, ' ');
        }

        /// <summary>
        /// All that a comment is made of, one at least. There can be some with nothing in them. The comment of a save
        /// that was made without the player is read like this.
        /// </summary>
        public static IReadOnlyList<string> Pieces(string comment) => comment.Split(PARTINGS);

        /// <param name="played">In milliseconds, as all times here.</param>
        /// <param name="hourDigits">How many digits the hours have at least.</param>
        public static string HoursAndMinutes(long played, int hourDigits)
        {
            long minutes = played / SECOND / SECONDS_OF_MINUTE;
            string hours = (minutes / SECONDS_OF_MINUTE).ToString($"D{hourDigits}", CultureInfo.InvariantCulture);
            return $"{hours}:{TwoDigits(minutes % SECONDS_OF_MINUTE)}";
        }

        public static string WithSeconds(long played) =>
            $"{HoursAndMinutes(played, 1)}:{TwoDigits(played / SECOND % SECONDS_OF_MINUTE)}";

        public static string Date(DateTime date) =>
            date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        private static int PartingIn(string comment) => comment.LastIndexOfAny(PARTINGS);

        private static string TwoDigits(long number) => number.ToString("D2", CultureInfo.InvariantCulture);
    }
}

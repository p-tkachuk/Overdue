using System;
using System.Collections.Generic;
using System.Text;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The lines of the box shown for the item pointed at. The text comes from the map's data, so its length and
    /// line breaks are limited.
    /// </summary>
    internal readonly struct TooltipContent
    {
        public const int MAX_DETAIL_LINES = 16;
        public const int MAX_LINE_LENGTH = 120;
        private const string CUT_MARK = "...";

        private TooltipContent(string title, string group, string details, string action)
        {
            Title = title;
            Group = group;
            Details = details;
            Action = action;
        }

        public string Title { get; }

        public string Group { get; }

        /// <summary>The item's further lines, joined; empty when it has none.</summary>
        public string Details { get; }

        /// <summary>What a left click does; empty when it does nothing.</summary>
        public string Action { get; }

        public static TooltipContent Of(SceneItem item)
        {
            var details = new StringBuilder();
            IReadOnlyList<string> lines = item.Details;
            int count = lines.Count;
            // When not all fit, the last line says how many were left out.
            int listed = count <= MAX_DETAIL_LINES ? count : MAX_DETAIL_LINES - 1;
            for (int index = 0; index < listed; index++)
            {
                AppendLine(details, OneLine(lines[index]));
            }

            if (listed < count)
            {
                AppendLine(details, $"{CUT_MARK} {count - listed} more lines");
            }

            string action = LeadsToMap(item) ? $"Left click to go to {OneLine(item.ExitMap)}" : string.Empty;
            return new TooltipContent(
                OneLine(item.Title), CategoryNames.Of(item.Category), details.ToString(), action);
        }

        /// <summary>Whether a left click on the item has a map to load.</summary>
        public static bool LeadsToMap(SceneItem item) => item != null && !string.IsNullOrEmpty(item.ExitMap);

        /// <summary>The text on one line, cut to the longest length shown.</summary>
        public static string OneLine(string text, int maxLength = MAX_LINE_LENGTH)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string line = text.IndexOfAny(new[] { '\r', '\n', '\t' }) < 0
                ? text
                : text.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            return line.Length <= maxLength
                ? line
                : line.Substring(0, Math.Max(0, maxLength - CUT_MARK.Length)) + CUT_MARK;
        }

        private static void AppendLine(StringBuilder text, string line)
        {
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            text.Append(line);
        }
    }
}

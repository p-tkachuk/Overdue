using System;
using System.Linq;

namespace Overdue.Settings
{
    /// <summary>What users can be called. Names that differ only in case are the same one.</summary>
    internal static class UserNames
    {
        /// <summary>The folder in which all users' settings are, so that nobody can be called that.</summary>
        public const string EVERYBODY = "global";

        private const int LONGEST = 32;

        private static readonly char[] FORBIDDEN = "./\\:*?\"%^<>|".ToCharArray();

        // Windows has these for devices. Not every version of it can have a folder called that.
        private static readonly string[] DEVICES =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

        public static bool IsAllowed(string name) =>
            !string.IsNullOrEmpty(name)
            && name.Length <= LONGEST
            && name.IndexOfAny(FORBIDDEN) < 0
            && !name.Any(char.IsControl)
            && !name.EndsWith(' ') // Windows would leave it out.
            && !DEVICES.Append(EVERYBODY).Any(other => AreSame(name, other));

        public static bool AreSame(string name, string other) =>
            string.Equals(name, other, StringComparison.OrdinalIgnoreCase);
    }
}

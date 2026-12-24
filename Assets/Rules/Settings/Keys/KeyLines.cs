using System;

namespace Overdue.Settings
{
    /// <summary>A line for each key, by its number; empty for one without a line.</summary>
    internal sealed class KeyLines
    {
        private readonly string[] lines = new string[KeyNames.COUNT];

        public KeyLines() => Clear();

        public string this[int key]
        {
            get => lines[key];
            set => lines[key] = value;
        }

        public static bool AreSame(string line, string other) =>
            string.Equals(line, other, StringComparison.OrdinalIgnoreCase);

        public void Clear() => Array.Fill(lines, string.Empty);

        public void CopyFrom(KeyLines other) => other.lines.CopyTo(lines, 0);

        /// <summary>Takes a line from all keys that have it.</summary>
        public void Take(string line)
        {
            for (int key = 0; key < lines.Length; key++)
            {
                if (AreSame(lines[key], line))
                {
                    lines[key] = string.Empty;
                }
            }
        }
    }
}

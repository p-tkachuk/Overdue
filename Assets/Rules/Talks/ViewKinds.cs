using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Dialogs;
using Overdue.Files;

namespace Overdue.Talks
{
    /// <summary>
    /// The kinds of views that a file of the game describes, one on each line: a name, and then words with a value in
    /// brackets, such as "close yaw(50) from(10 20 30)". It is read when the first one is asked for.
    /// </summary>
    internal sealed class ViewKinds
    {
        private const string FILE = "gameflow/caminfo.txt";

        private static readonly char[] LINE_ENDS = { '\r', '\n' };

        private readonly IGameFiles files;
        private Dictionary<string, WindowView> all;

        public ViewKinds(IGameFiles files)
        {
            this.files = files;
        }

        /// <param name="name">In any case.</param>
        /// <returns>What the file says of it; null when it has no such kind. Nobody is to change it.</returns>
        public WindowView Find(string name)
        {
            all ??= Read();
            return !string.IsNullOrEmpty(name) && all.TryGetValue(name, out WindowView kind) ? kind : null;
        }

        private Dictionary<string, WindowView> Read()
        {
            var kinds = new Dictionary<string, WindowView>(StringComparer.OrdinalIgnoreCase);
            if (!files.TryRead(FILE, out byte[] file))
            {
                return kinds;
            }

            // Each byte is a letter.
            var text = new string(Array.ConvertAll(file, letter => (char)letter));
            foreach (string whole in text.Split(LINE_ENDS, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = whole.Trim();
                int end = 0;
                while (end < line.Length && !char.IsWhiteSpace(line[end]))
                {
                    end++;
                }

                if (end > 0)
                {
                    kinds.TryAdd(line.Substring(0, end), ReadWords(line, end));
                }
            }

            return kinds;
        }

        private static WindowView ReadWords(string line, int at)
        {
            var kind = new WindowView();
            int open = line.IndexOf('(', at);
            int close = open < 0 ? -1 : line.IndexOf(')', open);
            while (close >= 0)
            {
                // Before the bracket there may also be words without a value.
                string word = line.Substring(at, open - at).TrimEnd();
                int begin = word.Length;
                while (begin > 0 && !char.IsWhiteSpace(word[begin - 1]))
                {
                    begin--;
                }

                Set(kind, word.Substring(begin), line.Substring(open + 1, close - open - 1));
                at = close + 1;
                open = line.IndexOf('(', at);
                close = open < 0 ? -1 : line.IndexOf(')', open);
            }

            return kind;
        }

        // Another word says nothing here.
        private static void Set(WindowView kind, string word, string value)
        {
            int number = (int)ViewMath.Usable(LeadingNumber.Of(value));
            switch (word.ToLowerInvariant())
            {
                case "from":
                    kind.From = value;
                    break;
                case "to":
                    kind.To = value;
                    break;
                case "yaw":
                    kind.Yaw = number;
                    break;
                case "pitch":
                    kind.Pitch = number;
                    break;
                case "far":
                    kind.Distance = number;
                    break;
                case "fwd":
                    kind.Ahead = number;
                    break;
                case "speed":
                    kind.Speed = number;
                    break;
                case "lag":
                    kind.Lag = number;
                    break;
                case "lift":
                    kind.Lift = number;
                    break;
                case "occlude":
                    kind.KeepsClear = number;
                    break;
                case "fov":
                    kind.Angle = number;
                    break;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Overdue.Menus
{
    /// <summary>How small games are written in a file: one record behind the other, with one value on a line.</summary>
    internal static class ModGameText
    {
        private const string GAME = "ARCADE", PLANET = "PLANET";
        private const string NAME = "name", FILE = "script", ENTRY = "switch", DESCRIPTION = "desc", PICTURE = "shot";
        private const string LINE_END = "\r\n";
        private const char SIGN = '=';

        private static readonly IReadOnlyList<string> KEYS = new[] { NAME, FILE, ENTRY, DESCRIPTION, PICTURE };

        /// <summary>The games of a file, in its order. What is no whole record is passed over.</summary>
        public static IReadOnlyList<ModGame> Read(string text)
        {
            var games = new List<ModGame>();

            // Null outside of the record of a game.
            Dictionary<string, string> record = null;
            using (var lines = new StringReader(text))
            {
                for (string line = lines.ReadLine(); line != null; line = lines.ReadLine())
                {
                    line = Bare(line);
                    if (Begins(line, GAME) || Begins(line, PLANET))
                    {
                        AddGame(games, record);
                        record = Begins(line, GAME) ? new Dictionary<string, string>() : null;
                    }
                    else if (record != null)
                    {
                        ReadValue(record, line);
                    }
                }
            }

            AddGame(games, record);
            return games;
        }

        /// <summary>The record of a game, to be put behind others.</summary>
        public static string Write(ModGame game)
        {
            var text = new StringBuilder(GAME + LINE_END);
            WriteValue(text, NAME, game.Name);
            WriteValue(text, FILE, game.File);
            WriteValue(text, ENTRY, game.Entry);
            if (game.Description.Length > 0)
            {
                WriteValue(text, DESCRIPTION, game.Description);
            }

            if (game.Picture.Length > 0)
            {
                WriteValue(text, PICTURE, game.Picture);
            }

            return text.ToString();
        }

        /// <summary>What has to stand between a file and a record that is put behind it.</summary>
        public static string Gap(string file) =>
            file.Length == 0 || file.EndsWith("\n", StringComparison.Ordinal) ? string.Empty : LINE_END;

        private static string Bare(string text) => text.Trim(' ', '\t');

        private static bool Begins(string text, string with) =>
            text.StartsWith(with, StringComparison.OrdinalIgnoreCase);

        private static void ReadValue(Dictionary<string, string> record, string line)
        {
            int sign = line.IndexOf(SIGN);
            if (sign < 0)
            {
                return;
            }

            foreach (string key in KEYS)
            {
                // The first one of a record counts, also when it is empty.
                if (Begins(line.Substring(0, sign), key))
                {
                    record.TryAdd(key, Bare(line.Substring(sign + 1)));
                }
            }
        }

        private static void AddGame(List<ModGame> games, Dictionary<string, string> record)
        {
            if (record == null || !record.ContainsKey(NAME))
            {
                return;
            }

            string Value(string key) => record.TryGetValue(key, out string value) ? value : string.Empty;
            var game = new ModGame(Value(NAME), Value(FILE), Value(ENTRY), Value(DESCRIPTION), Value(PICTURE));
            if (game.IsWhole)
            {
                games.Add(game);
            }
        }

        // A value has only one line.
        private static void WriteValue(StringBuilder text, string key, string value) => text.Append(key).Append(SIGN)
            .Append(value.Replace(LINE_END, " ").Replace('\n', ' ').Replace('\r', ' ')).Append(LINE_END);
    }
}

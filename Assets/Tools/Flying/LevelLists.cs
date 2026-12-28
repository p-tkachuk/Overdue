using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Overdue.Files;

namespace Overdue.Tools.Flying
{
    /// <summary>What music and scenes the game's files have for a map.</summary>
    internal static class LevelLists
    {
        private const string MUSIC = "music";
        private const string TRACK = ".mp3";
        private const string SCRIPTS = "scripts";
        private const string SCRIPT = ".s";
        private const string DIALOGS = "gameflow/{0}.ape";

        /// <summary>
        /// The tracks, by the names that the game's data has for them: first those that the map's dialogs name, then all
        /// others.
        /// </summary>
        public static IReadOnlyList<Track> Tracks(IGameFiles files, string map)
        {
            var named = new List<string>();
            if (files.TryRead(string.Format(DIALOGS, NameOfDialogs(map)), out byte[] dialogs))
            {
                // The names stand in the file as plain text, each in a line that asks for the track.
                foreach (Match track in Regex.Matches(
                    Encoding.ASCII.GetString(dialogs), @"[\w\\/.\-]+\.mp3", RegexOptions.IgnoreCase))
                {
                    named.Add(track.Value.Replace('\\', '/').ToLowerInvariant());
                }
            }

            IEnumerable<string> all = FoldersIn(files, MUSIC).SelectMany(folder => files.List(folder, TRACK))
                .Select(path => path.Replace('\\', '/').ToLowerInvariant().Substring(MUSIC.Length + 1));
            return named.Distinct().Select(name => new Track(name, true))
                .Concat(all.Distinct().Except(named).OrderBy(name => name, StringComparer.Ordinal)
                    .Select(name => new Track(name, false)))
                .ToList();
        }

        /// <summary>The names of the scripts that are named after the map, sorted.</summary>
        public static IReadOnlyList<string> Scenes(IGameFiles files, string map) =>
            files.List(SCRIPTS, SCRIPT).Select(Path.GetFileNameWithoutExtension)
                .Where(name => name.StartsWith(map.TrimEnd('_') + "_", StringComparison.OrdinalIgnoreCase))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();

        // Some maps come in two files, of which the second has a "_" behind its name.
        private static string NameOfDialogs(string map) =>
            map.EndsWith("_", StringComparison.Ordinal) ? map.Substring(0, map.Length - 1) : map;

        private static IEnumerable<string> FoldersIn(IGameFiles files, string folder) =>
            files.Folders(folder).SelectMany(inner => FoldersIn(files, inner)).Prepend(folder);
    }

    /// <summary>A track of music in <see cref="LevelLists"/>.</summary>
    internal readonly struct Track
    {
        public Track(string name, bool isOfMap)
        {
            Name = name;
            IsOfMap = isOfMap;
        }

        public string Name { get; }

        /// <summary>Whether the map's own dialogs ask for it.</summary>
        public bool IsOfMap { get; }
    }
}

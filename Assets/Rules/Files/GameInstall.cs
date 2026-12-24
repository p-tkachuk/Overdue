using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Overdue.Files
{
    /// <summary>
    /// Finds the player's installed copy of the game, which everything is read from: a folder given on the command
    /// line or chosen before, else a Steam or GOG install found on the computer.
    /// </summary>
    public static class GameInstall
    {
        /// <summary>The command-line switch that names the game's folder: <c>-anoxdata "D:\Games\Anachronox"</c>.</summary>
        public const string COMMAND_LINE_SWITCH = "-anoxdata";

        /// <summary>Steam's id for Anachronox, as the install's <c>steam_appid.txt</c> has it.</summary>
        public const string STEAM_APP_ID = "242940";

        private const string DATA_FOLDER = "anoxdata";

        // Files every release has in its data folder.
        private static readonly string[] REQUIRED_FILES = { "MAPS.dat", "GAMEFLOW.dat", "MODELS.dat" };

        // "path" "D:\\SteamLibrary" in libraryfolders.vdf; older files write "1" "D:\\SteamLibrary".
        private static readonly Regex LIBRARY_PATH = new Regex(
            "^\\s*\"(?:path|\\d+)\"\\s+\"(?<path>[^\"]+)\"", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private static readonly Regex INSTALL_DIR = new Regex(
            "\"installdir\"\\s+\"(?<dir>[^\"]+)\"", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// The data folder of a folder that holds the game, either the install folder or its "anoxdata" itself;
        /// null when it holds no game.
        /// </summary>
        public static string ToDataFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return null;
            }

            try
            {
                string trimmed = folder.Trim().Trim('"');
                if (IsDataFolder(trimmed))
                {
                    return Path.GetFullPath(trimmed);
                }

                string inside = Path.Combine(trimmed, DATA_FOLDER);
                return IsDataFolder(inside) ? Path.GetFullPath(inside) : null;
            }
            // A path with characters Windows refuses is no game.
            catch (Exception error) when (error is ArgumentException || error is NotSupportedException
                || error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// Why the folder holds no game, in words for the player: none written, no such folder, or which of the
        /// archives every release has are missing from it and from the "anoxdata" in it. Null when it holds the game
        /// (<see cref="ToDataFolder"/> finds it).
        /// </summary>
        public static string WhyNoGame(string folder)
        {
            if (ToDataFolder(folder) != null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(folder))
            {
                return "Write the folder where Anachronox is installed first.";
            }

            string trimmed = folder.Trim().Trim('"');
            try
            {
                if (!Directory.Exists(trimmed))
                {
                    return $"There is no folder {trimmed}.";
                }

                // The one of the two that has more of the archives is the one meant.
                string inside = Path.Combine(trimmed, DATA_FOLDER);
                string[] missingHere = REQUIRED_FILES.Where(name => !File.Exists(Path.Combine(trimmed, name))).ToArray();
                string[] missingInside = Directory.Exists(inside)
                    ? REQUIRED_FILES.Where(name => !File.Exists(Path.Combine(inside, name))).ToArray()
                    : REQUIRED_FILES;
                bool isInside = missingInside.Length < missingHere.Length;
                string[] missing = isInside ? missingInside : missingHere;
                if (missing.Length == REQUIRED_FILES.Length)
                {
                    return $"No Anachronox in {trimmed}: neither it nor an {DATA_FOLDER} folder in it holds the " +
                        $"game's archives ({string.Join(", ", REQUIRED_FILES)}).";
                }

                return $"{(isInside ? inside : trimmed)} has only part of the game: {string.Join(", ", missing)} " +
                    "missing.";
            }
            catch (Exception error) when (error is ArgumentException || error is NotSupportedException
                || error is IOException || error is UnauthorizedAccessException)
            {
                return $"{trimmed} cannot be read: {error.Message}";
            }
        }

        /// <summary>Whether the folder is a game's "anoxdata", by the archives every release has.</summary>
        public static bool IsDataFolder(string folder) =>
            Directory.Exists(folder) && REQUIRED_FILES.All(name => File.Exists(Path.Combine(folder, name)));

        /// <summary>
        /// The first of these that holds the game, in order: the folder after <see cref="COMMAND_LINE_SWITCH"/> on the
        /// command line, the folders the caller knows, such as a remembered choice, then the Steam and
        /// GOG installs found. Null when there is none.
        /// </summary>
        public static string Find(IReadOnlyList<string> commandLine, params string[] known)
        {
            return Candidates(commandLine, known).Select(ToDataFolder).FirstOrDefault(found => found != null);
        }

        /// <summary>The folders <see cref="Find"/> tries, in its order; they need not exist.</summary>
        public static IEnumerable<string> Candidates(IReadOnlyList<string> commandLine, IEnumerable<string> known)
        {
            for (int i = 0; commandLine != null && i + 1 < commandLine.Count; i++)
            {
                if (string.Equals(commandLine[i], COMMAND_LINE_SWITCH, StringComparison.OrdinalIgnoreCase))
                {
                    yield return commandLine[i + 1];
                }
            }

            foreach (string folder in known ?? Enumerable.Empty<string>())
            {
                yield return folder;
            }

            foreach (string folder in SteamInstalls())
            {
                yield return folder;
            }

            foreach (string folder in GogInstalls())
            {
                yield return folder;
            }
        }

        /// <summary>The library folders a Steam "libraryfolders.vdf" lists, unescaped.</summary>
        public static IEnumerable<string> ReadLibraryFolders(string vdfText) =>
            LIBRARY_PATH.Matches(vdfText).Cast<Match>().Select(match => match.Groups["path"].Value.Replace("\\\\", "\\"));

        // Steam's own folder in its usual places and on every drive, then each library it lists. In a library the
        // app's manifest names the install's folder, "Anachronox" unless the user moved it.
        private static IEnumerable<string> SteamInstalls()
        {
            var roots = new List<string>();
            AddUnder(roots, Environment.GetEnvironmentVariable("ProgramFiles(x86)"), "Steam");
            AddUnder(roots, Environment.GetEnvironmentVariable("ProgramFiles"), "Steam");
            foreach (string drive in Drives())
            {
                AddUnder(roots, drive, "Steam");
                AddUnder(roots, drive, "SteamLibrary");
                AddUnder(roots, drive, "Program Files (x86)", "Steam");
                AddUnder(roots, drive, "Games", "Steam");
                AddUnder(roots, drive, "Games", "SteamLibrary");
            }

            var libraries = new List<string>(roots);
            foreach (string root in roots)
            {
                string listing = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (TryReadText(listing, out string text))
                {
                    libraries.AddRange(ReadLibraryFolders(text));
                }
            }

            foreach (string library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string apps = Path.Combine(library, "steamapps");
                string installDir = "Anachronox";
                if (TryReadText(Path.Combine(apps, $"appmanifest_{STEAM_APP_ID}.acf"), out string manifest))
                {
                    Match match = INSTALL_DIR.Match(manifest);
                    if (match.Success)
                    {
                        installDir = match.Groups["dir"].Value;
                    }
                }

                yield return Path.Combine(apps, "common", installDir);
            }
        }

        // GOG's usual install places; GOG Galaxy's own games folder included.
        private static IEnumerable<string> GogInstalls()
        {
            var folders = new List<string>();
            AddUnder(folders, Environment.GetEnvironmentVariable("ProgramFiles(x86)"), "GOG Galaxy", "Games", "Anachronox");
            AddUnder(folders, Environment.GetEnvironmentVariable("ProgramFiles(x86)"), "GOG.com", "Anachronox");
            foreach (string drive in Drives())
            {
                AddUnder(folders, drive, "GOG Games", "Anachronox");
                AddUnder(folders, drive, "GOG Galaxy", "Games", "Anachronox");
                AddUnder(folders, drive, "Games", "Anachronox");
                AddUnder(folders, drive, "Anachronox");
            }

            return folders;
        }

        private static IEnumerable<string> Drives()
        {
            try
            {
                return Directory.GetLogicalDrives();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return Array.Empty<string>();
            }
        }

        private static void AddUnder(List<string> folders, string root, params string[] parts)
        {
            if (!string.IsNullOrEmpty(root))
            {
                folders.Add(Path.Combine(new[] { root }.Concat(parts).ToArray()));
            }
        }

        private static bool TryReadText(string path, out string text)
        {
            try
            {
                text = File.Exists(path) ? File.ReadAllText(path) : null;
                return text != null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                text = null;
                return false;
            }
        }
    }
}

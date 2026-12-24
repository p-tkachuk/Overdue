using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Asking;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>
    /// The part with all it needs made up: files, the table of numbers, the other parts' commands, the log, and a
    /// folder to write into below the temp folder, which is deleted at the end.
    /// </summary>
    internal sealed class MadeUpProgram : IDisposable
    {
        public const string START = "configs/default.cfg";
        public const string EVERYBODYS = "save/global/settings.cfg";

        private const int ROW = 36;

        // The numbers by which saves know the keys that the tests look at, but for those of one character.
        private static readonly Dictionary<string, int> NUMBERS =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "TAB", 9 }, { "ESCAPE", 27 }, { "UPARROW", 128 }, { "DOWNARROW", 129 }, { "LEFTARROW", 130 },
                { "RIGHTARROW", 131 }, { "CTRL", 133 }, { "F1", 135 }, { "MOUSE3", 202 },
            };

        public MadeUpProgram(string start = "")
        {
            Files.Write(START, start);
            Texts.All["SettingNumbers"] = Numbers();
        }

        public MadeUpConfig Files { get; } = new MadeUpConfig();

        public MadeUpTables Texts { get; } = new MadeUpTables();

        public MadeUpCommands Commands { get; } = new MadeUpCommands();

        public List<string> Log { get; } = new List<string>();

        public string Folder { get; private set; } =
            Path.Combine(Path.GetTempPath(), "overdue-settings-" + Guid.NewGuid().ToString("N"));

        public ISettings Settings { get; private set; }

        public IKeys Keys { get; private set; }

        public IConsole Console { get; private set; }

        /// <summary>The settings' numbers as the table has them: 38 rows, each with three that count.</summary>
        public static byte[] Numbers()
        {
            var numbers = new byte[SettingNames.ALL.Length * ROW];
            for (int row = 0; row < SettingNames.ALL.Length; row++)
            {
                (float lowest, float highest, float start) = SettingNames.Numbers(row);
                byte[] others = Enumerable.Repeat((byte)0xAB, ROW).ToArray();
                BitConverter.GetBytes(lowest).CopyTo(others, 0);
                BitConverter.GetBytes(highest).CopyTo(others, 4);
                BitConverter.GetBytes(start).CopyTo(others, 8);
                others.CopyTo(numbers, row * ROW);
            }

            return numbers;
        }

        public MadeUpProgram Begin()
        {
            (Settings, Keys, Console) = SettingsUnderTest.Create(Files, Texts, Commands, Folder, Log.Add);
            return this;
        }

        /// <summary>The program is started anew with the same files and the same folder.</summary>
        public MadeUpProgram Again()
        {
            Commands.Forget();
            return Begin();
        }

        /// <summary>Begins, with a user taken.</summary>
        public MadeUpProgram For(string user)
        {
            Begin();
            Settings.Load(user);
            Commands.Carried.Clear();
            Log.Clear();
            return this;
        }

        /// <summary>Lines for the console, carried out at once.</summary>
        public void Run(string lines)
        {
            Console.Add(lines);
            Console.Run();
        }

        /// <summary>The line of a key in the set in use.</summary>
        public string Line(string key) =>
            Keys.Line(Keys.InUse, key.Length == 1 ? char.ToLowerInvariant(key[0]) : NUMBERS[key]);

        /// <summary>What the part has written; null if it was not written.</summary>
        public string Written(string path)
        {
            string place = PlaceOf(path);
            return File.Exists(place) ? GameText.ENCODING.GetString(File.ReadAllBytes(place)) : null;
        }

        /// <summary>Puts a file where the part writes.</summary>
        public void WriteOurs(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PlaceOf(path)));
            File.WriteAllBytes(PlaceOf(path), GameText.ENCODING.GetBytes(content));
        }

        /// <summary>From now on nothing can be written: a file lies where the folder would be.</summary>
        public void Block()
        {
            Folder = Path.GetTempFileName();
        }

        public void Dispose()
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, recursive: true);
            }

            File.Delete(Folder);
        }

        private string PlaceOf(string path) => Path.Combine(Folder, path.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Files by their paths, with the folders they are in.</summary>
    internal sealed class MadeUpConfig : IGameFiles
    {
        private readonly MadeUpFiles files = new MadeUpFiles();

        public string Folder => files.Folder;

        /// <summary>The paths of files that are there and cannot be read.</summary>
        public HashSet<string> Broken { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void Write(string path, string content) => files.All[path] = GameText.ENCODING.GetBytes(content);

        public bool TryRead(string path, out byte[] file) =>
            Broken.Contains(path) ? throw new IOException("made-up damage") : files.TryRead(path, out file);

        public bool TryFind(string path, out string place) => files.TryFind(path, out place);

        public IReadOnlyList<string> List(string folder, string ending) => files.List(folder, ending);

        public IReadOnlyList<string> Folders(string folder) => files.All.Keys
            .Where(path => path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)
                && path.IndexOf('/', folder.Length + 1) > 0)
            .Select(path => path.Substring(0, path.IndexOf('/', folder.Length + 1)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// The other parts' commands. Every call of a name that begins with "test" is noted, as are those of names that are
    /// added; any other name is one that nobody carries out.
    /// </summary>
    internal sealed class MadeUpCommands : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> added =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The calls so far: the name and the arguments, with a stroke between them.</summary>
        public List<string> Carried { get; } = new List<string>();

        /// <summary>The names that nobody carries out.</summary>
        public List<string> Unknown { get; } = new List<string>();

        /// <summary>The last call, to be looked at while it is carried out.</summary>
        public Action<ICall> Seen { get; set; }

        public void Add(string name, Action<ICall> command) => added[name] = command;

        public void Forget() => added.Clear();

        public bool Has(string name) =>
            added.ContainsKey(name) || name.StartsWith("test", StringComparison.OrdinalIgnoreCase);

        public bool Run(ICall call)
        {
            if (added.TryGetValue(call.Name, out Action<ICall> command))
            {
                command(call);
                return true;
            }

            if (!Has(call.Name))
            {
                Unknown.Add(call.Name);
                return false;
            }

            Carried.Add(string.Join("|", Enumerable.Range(0, call.Count).Select(call.Text).Prepend(call.Name)));
            Seen?.Invoke(call);
            return true;
        }
    }
}

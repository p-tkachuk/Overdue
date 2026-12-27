using System;
using System.Collections.Generic;
using System.Text;
using Overdue.Battles;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>A made-up copy with a few files of battles, and what is read from them.</summary>
    internal sealed class MadeUpBattleFiles : IGameFiles
    {
        private const string TACTICS = "battle/ai/rat.txt";

        /// <summary>A block that every layout needs.</summary>
        public const string ARENA = "{\n\"classname\" \"info_battle_manager\"\n\"uid\" \"99\"\n}\n";

        private readonly Dictionary<string, byte[]> files =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        private readonly IBattleFiles read;

        public MadeUpBattleFiles() => read = BattleFilesUnderTest.Of(this, Logged.Add);

        public List<string> Logged { get; } = new List<string>();

        public string Folder => throw new NotSupportedException("Nobody needs the folder here.");

        /// <summary>Reads one layout.</summary>
        public static BattleLayout Layout(string text) => new MadeUpBattleFiles().LayoutOf(text);

        /// <summary>Reads a layout of an arena and one more block with these lines, and gives that block.</summary>
        public static Block Block(params string[] lines) =>
            Layout("{\n" + string.Join("\n", lines) + "\n}\n" + ARENA).Blocks[0];

        /// <summary>Reads tactics.</summary>
        public static Tactics Tactics(string text) => new MadeUpBattleFiles().TacticsOf(text);

        /// <summary>The one move of tactics that have no other.</summary>
        public static Move Move(string line) => Tactics("default\n{\n\t" + line + "\n}\n").Rules[0].Moves[0];

        /// <summary>The conditions of a rule.</summary>
        public static IReadOnlyList<Condition> Conditions(string line) =>
            Tactics(line + "\n{\n\t(pass)\n}\n").Rules[0].Conditions;

        public BattleLayout LayoutOf(string text)
        {
            Put("battle/cellar/cellar2/cellar2.bed", text);
            return read.Layout("cellar", 2);
        }

        public Tactics TacticsOf(string text)
        {
            Put(TACTICS, text);
            return read.Tactics(TACTICS);
        }

        public BattleLayout LayoutAt(string map, int number) => read.Layout(map, number);

        public Tactics TacticsAt(string path) => read.Tactics(path);

        // One byte a letter.
        public void Put(string path, string text) => files[path] = Encoding.GetEncoding(28591).GetBytes(text);

        public bool TryRead(string path, out byte[] file) => files.TryGetValue(path, out file);

        public bool TryFind(string path, out string place) =>
            throw new NotSupportedException("Nobody plays these files.");

        public IReadOnlyList<string> List(string folder, string ending) =>
            throw new NotSupportedException("Nobody looks round here.");

        public IReadOnlyList<string> Folders(string folder) =>
            throw new NotSupportedException("Nobody looks round here.");
    }
}

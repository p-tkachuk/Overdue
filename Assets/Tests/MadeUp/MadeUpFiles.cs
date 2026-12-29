using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Files by their paths, as if they were installed.</summary>
    internal sealed class MadeUpFiles : IGameFiles
    {
        public Dictionary<string, byte[]> All { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Nothing lies there: who asks only wants to name it.</summary>
        public string Folder => "D:\\Games\\Made Up\\data";

        public bool TryRead(string path, out byte[] file) =>
            All.TryGetValue(path.Replace('\\', '/').TrimStart('/'), out file);

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => All.Keys
            .Where(path => path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)
                && path.EndsWith(ending, StringComparison.OrdinalIgnoreCase)
                && path.IndexOf('/', folder.Length + 1) < 0)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();

        public IReadOnlyList<string> Folders(string folder) => All.Keys
            .Where(path => path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase))
            .Select(path => path.Substring(folder.Length + 1).Split('/'))
            .Where(parts => parts.Length > 1)
            .Select(parts => folder + "/" + parts[0])
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Tables and texts by their names. A text here has no places for values.</summary>
    internal sealed class MadeUpTables : IGameTexts
    {
        public Dictionary<string, byte[]> All { get; } = new Dictionary<string, byte[]>();

        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            Texts.TryGetValue(name, out string text) ? text : "#" + name;

        public bool HasText(string name) => Texts.ContainsKey(name);

        public byte[] Table(string name) => All.TryGetValue(name, out byte[] table) ? table : Array.Empty<byte>();
    }
}

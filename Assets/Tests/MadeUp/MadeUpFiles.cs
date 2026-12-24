using System;
using System.Collections.Generic;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Files by their paths, as if they were installed.</summary>
    internal sealed class MadeUpFiles : IGameFiles
    {
        public Dictionary<string, byte[]> All { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file) =>
            All.TryGetValue(path.Replace('\\', '/').TrimStart('/'), out file);

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>Tables by their names; no texts.</summary>
    internal sealed class MadeUpTables : IGameTexts
    {
        public Dictionary<string, byte[]> All { get; } = new Dictionary<string, byte[]>();

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) => "#" + name;

        public bool HasText(string name) => false;

        public byte[] Table(string name) => All.TryGetValue(name, out byte[] table) ? table : Array.Empty<byte>();
    }
}

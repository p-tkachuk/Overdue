using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>The installed game, as far as this part reads it: the table of classes, or not even that.</summary>
    internal sealed class TableFile : IGameFiles
    {
        private const string TABLE = "models/entity.dat";

        private readonly string table;

        /// <param name="table">Null when there is no such file.</param>
        public TableFile(string table) => this.table = table;

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file)
        {
            bool isThere = table != null && string.Equals(path, TABLE, StringComparison.OrdinalIgnoreCase);
            file = isThere ? GameText.ENCODING.GetBytes(table) : null;
            return isThere;
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }
}

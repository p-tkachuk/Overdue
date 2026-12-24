using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Parties
{
    /// <summary>The records of the installed game, read when the first one is asked for.</summary>
    internal sealed class GameRecords : IGameRecords
    {
        private const string FOLDER = "objects";
        private const string ENDING = ".gdb";

        private readonly IGameFiles files;

        // Several threads can ask at once, and then one of them reads and the others wait.
        private readonly Lazy<(IReadOnlyCollection<GameRecord> All, Dictionary<string, GameRecord> ByName)> records;

        public GameRecords(IGameFiles files)
        {
            this.files = files;
            records = new Lazy<(IReadOnlyCollection<GameRecord>, Dictionary<string, GameRecord>)>(ReadAll);
        }

        public IReadOnlyCollection<GameRecord> All => records.Value.All;

        public GameRecord Find(string name) =>
            name != null && records.Value.ByName.TryGetValue(name, out GameRecord record) ? record : null;

        private (IReadOnlyCollection<GameRecord>, Dictionary<string, GameRecord>) ReadAll()
        {
            var read = new List<GameRecord>();
            ReadFolder(FOLDER, read);
            var byName = new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);
            foreach (GameRecord record in read)
            {
                // The last one of a name counts.
                byName[record.Name] = record;
            }

            return (read.Where(record => byName[record.Name] == record).ToArray(), byName);
        }

        private void ReadFolder(string folder, List<GameRecord> read)
        {
            foreach (string path in files.List(folder, ENDING))
            {
                read.AddRange(RecordReader.Read(TextOf(path)));
            }

            foreach (string inner in files.Folders(folder))
            {
                ReadFolder(inner, read);
            }
        }

        // Nothing for a file that cannot be read.
        private string TextOf(string path)
        {
            try
            {
                return files.TryRead(path, out byte[] file) ? GameText.ENCODING.GetString(file) : string.Empty;
            }
            catch (Exception trouble) when (
                trouble is IOException || trouble is UnauthorizedAccessException || trouble is InvalidDataException)
            {
                return string.Empty;
            }
        }
    }
}

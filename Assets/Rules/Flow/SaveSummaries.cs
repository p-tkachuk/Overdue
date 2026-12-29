using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Saves;

namespace Overdue.Flow
{
    /// <summary>
    /// What the list tells of each save. Reading one takes some milliseconds, so that is done once, and again only when
    /// the file was written anew. May be asked from several threads: whoever comes second waits for one save at most.
    /// </summary>
    internal sealed class SaveSummaries
    {
        private readonly DiskFiles disk;
        private readonly ISaves saves;
        private readonly Action<string> log;

        // By the places of the files. None is ever let go: a save of the game's is asked for again when ours in the
        // same slot is deleted. Whoever uses it locks it.
        private readonly Dictionary<string, SaveSummary> known =
            new Dictionary<string, SaveSummary>(StringComparer.OrdinalIgnoreCase);

        public SaveSummaries(DiskFiles disk, ISaves saves, Action<string> log)
        {
            this.disk = disk;
            this.saves = saves;
            this.log = log;
        }

        /// <returns>False for a file that is broken or cannot be read now.</returns>
        public bool TryGet(SaveFile file, out SaveSummary summary)
        {
            lock (known)
            {
                if (!known.TryGetValue(file.Place, out summary) || !summary.IsOf(file))
                {
                    // Not kept when it could not be opened, so it is tried again.
                    if (!disk.TryRead(file.Place, out byte[] content))
                    {
                        return false;
                    }

                    summary = new SaveSummary(file, ReadOrNull(file.Place, content));
                    known[file.Place] = summary;
                }

                return !summary.IsBroken;
            }
        }

        private ISave ReadOrNull(string place, byte[] content)
        {
            try
            {
                return saves.Read(content);
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"{place} is broken: {problem.Message}");
                return null;
            }
        }
    }

    /// <summary>What the list tells of a save, and of which state of its file that is.</summary>
    internal sealed class SaveSummary
    {
        private readonly DateTime fileWritten;
        private readonly long length;

        /// <param name="save">Null for a broken one. It is not kept, as the whole story is in it.</param>
        public SaveSummary(SaveFile file, ISave save)
        {
            fileWritten = file.WrittenUtc;
            length = file.Length;
            IsBroken = save == null;
            Comment = save?.Comment;
            Played = save?.Played ?? 0;
            Written = save?.Written ?? file.WrittenUtc;
        }

        public bool IsBroken { get; }

        public string Comment { get; }

        public long Played { get; }

        /// <summary>When the save was written, in UTC: as it says itself, or else as its file does.</summary>
        public DateTime Written { get; }

        /// <summary>Whether the file is still the one that was read.</summary>
        public bool IsOf(SaveFile file) => file.WrittenUtc == fileWritten && file.Length == length;
    }
}

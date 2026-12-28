using System;
using System.IO;

namespace Overdue.Flow
{
    /// <summary>
    /// The files that the program writes. Their paths have a "/" between the folders. What goes wrong with one is a
    /// line in the log.
    /// </summary>
    internal sealed class OwnFiles
    {
        // Behind the name of a file that is not whole yet.
        private const string UNFINISHED = ".new";

        private readonly string folder;
        private readonly Action<string> log;
        private readonly DiskFiles disk;

        public OwnFiles(string folder, Action<string> log)
        {
            this.folder = folder;
            this.log = log;
            disk = new DiskFiles(log);
        }

        public bool Has(string path) => File.Exists(PlaceOf(path));

        /// <returns>False when it is not there or cannot be read, as when another program has it open.</returns>
        public bool TryRead(string path, out byte[] file) => disk.TryRead(PlaceOf(path), out file);

        /// <summary>Writes a file, or puts it in the place of an old one, which is there until then.</summary>
        /// <returns>False when it could not. Then all is as it was.</returns>
        public bool TryWrite(string path, byte[] file)
        {
            string place = PlaceOf(path);
            string unfinished = place + UNFINISHED;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(place));
                WriteWhole(unfinished, file);
                FileSwap.Put(unfinished, place);
                return true;
            }
            catch (Exception problem) when (DiskFiles.IsOfDisk(problem))
            {
                log($"{path} cannot be written: {problem.Message}");
                Delete(path + UNFINISHED);
                return false;
            }
        }

        /// <summary>
        /// Writes a file for which an old one must not be taken: when it could not be written, there is none.
        /// </summary>
        /// <param name="file">Null for none.</param>
        /// <returns>Whether it is written.</returns>
        public bool WriteOrDelete(string path, byte[] file)
        {
            bool isWritten = file != null && TryWrite(path, file);
            if (!isWritten)
            {
                Delete(path);
            }

            return isWritten;
        }

        /// <summary>Deletes a file if it is there.</summary>
        public void Delete(string path)
        {
            try
            {
                if (Has(path))
                {
                    File.Delete(PlaceOf(path));
                }
            }
            catch (Exception problem) when (DiskFiles.IsOfDisk(problem))
            {
                log($"{path} cannot be deleted: {problem.Message}");
            }
        }

        // Not only for the system to write some time, as the old one is gone afterwards.
        private static void WriteWhole(string place, byte[] file)
        {
            using var stream = new FileStream(place, FileMode.Create, FileAccess.Write, FileShare.None);
            stream.Write(file, 0, file.Length);
            stream.Flush(true);
        }

        // Not by Path.Combine, which throws for a name with letters that no file can have.
        private string PlaceOf(string path) => folder + "/" + path;
    }
}

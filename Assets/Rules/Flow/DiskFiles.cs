using System;
using System.Collections.Generic;
using System.IO;

namespace Overdue.Flow
{
    /// <summary>Reads files by where they lie on the disk. What goes wrong with one is a line in the log.</summary>
    internal sealed class DiskFiles
    {
        private readonly Action<string> log;

        public DiskFiles(Action<string> log)
        {
            this.log = log;
        }

        /// <summary>Whether something is only wrong with a file or its folder, and not with the program.</summary>
        public static bool IsOfDisk(Exception problem) =>
            problem is IOException || problem is UnauthorizedAccessException;

        /// <returns>False when it is not there or cannot be read, as when another program has it open.</returns>
        public bool TryRead(string place, out byte[] file)
        {
            try
            {
                file = File.ReadAllBytes(place);
                return true;
            }
            catch (Exception problem) when (IsOfDisk(problem))
            {
                log($"{place} cannot be read: {problem.Message}");
                file = null;
                return false;
            }
        }

        /// <summary>The files right in a folder, as they are now; none when there is no such folder.</summary>
        public IReadOnlyList<FileInfo> In(string folder)
        {
            try
            {
                return Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles() : Array.Empty<FileInfo>();
            }
            catch (Exception problem) when (IsOfDisk(problem))
            {
                log($"{folder} cannot be looked through: {problem.Message}");
                return Array.Empty<FileInfo>();
            }
        }
    }
}

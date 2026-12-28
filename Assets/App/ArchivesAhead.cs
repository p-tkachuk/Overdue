using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Overdue.App
{
    /// <summary>
    /// Goes once through the archives of the game, so that Windows has them in memory when something out of them is
    /// asked for. On a hard disk each file that is read for the first time takes some milliseconds up to a tenth of a
    /// second, however small it is, and one scene asks for dozens. Nothing is kept here: Windows gives the room to
    /// others when they want it. Whoever else reads goes first.
    /// </summary>
    internal sealed class ArchivesAhead : IDisposable
    {
        private const string ARCHIVE = ".dat", PATCH = ".zip";
        private const int PIECE = 1 << 20;

        // Of a file's settings the one that says how urgent its reading is, and the least that there is.
        private const int URGENCY = 12;
        private const long LEAST_URGENT = 0;

        // How long it stands back at a time, in milliseconds.
        private const int WAIT = 50;

        private readonly Func<bool> isDiskWanted;
        private readonly Thread thread;
        private volatile bool isOver;

        /// <param name="folder">That of the game's data.</param>
        /// <param name="isDiskWanted">Whether the game waits for the disk now. Asked on another thread.</param>
        public ArchivesAhead(string folder, Func<bool> isDiskWanted)
        {
            this.isDiskWanted = isDiskWanted;
            thread = new Thread(() => Read(folder))
            {
                Name = "Archives ahead", IsBackground = true, Priority = System.Threading.ThreadPriority.Lowest,
            };
            thread.Start();
        }

        /// <summary>Ends it, behind the piece that is being read.</summary>
        public void Dispose()
        {
            isOver = true;
            thread.Join();
        }

        private void Read(string folder)
        {
            try
            {
                // The small ones first: they have the scripts, the dialogs and the sparks.
                foreach (FileInfo file in new DirectoryInfo(folder).GetFiles().Where(IsArchive).OrderBy(one => one.Length))
                {
                    ReadThrough(file.FullName);
                }
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                // Whoever needs something out of it reads it himself, and says what is wrong.
            }
        }

        private static bool IsArchive(FileInfo file) =>
            file.Extension.Equals(ARCHIVE, StringComparison.OrdinalIgnoreCase)
            || file.Extension.Equals(PATCH, StringComparison.OrdinalIgnoreCase);

        private void ReadThrough(string place)
        {
            var piece = new byte[PIECE];
            using var file = new FileStream(place, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
            StandBack(file.SafeFileHandle);
            while (!isOver && file.Read(piece, 0, piece.Length) > 0)
            {
                while (!isOver && isDiskWanted())
                {
                    Thread.Sleep(WAIT);
                }
            }
        }

        // Where it cannot be said, it is read like any other.
        private static void StandBack(SafeFileHandle file)
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                long urgency = LEAST_URGENT;
                SetFileInformationByHandle(file, URGENCY, ref urgency, sizeof(int));
            }
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetFileInformationByHandle(
            SafeFileHandle file, int setting, ref long value, int size);
    }
}

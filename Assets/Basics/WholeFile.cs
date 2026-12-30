using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Overdue.Basics
{
    /// <summary>
    /// Writes files that are never seen half written: a new one is made beside the old one, and put in its place in one
    /// step. Whoever looks finds the old one or the new one, and never none.
    /// </summary>
    public static class WholeFile
    {
        // Behind the name of a file that is not whole yet.
        private const string UNFINISHED = ".new";

        private const int REPLACES = 1;

        // Windows refuses it while another program has the old file open, as one that looks for viruses does for a
        // moment. So it is tried for about a quarter of a second, with so many milliseconds between two tries.
        private const int TRIES = 20;
        private const int WAIT = 10;

        /// <summary>Writes a file, or puts it in the place of an old one, which is there until then.</summary>
        /// <param name="place">In a folder that is there.</param>
        /// <param name="isAwaited">
        /// Whether to wait until the new one is on the disk. Without that both can be lost when the computer goes off
        /// right behind it, but not when only the program ends.
        /// </param>
        /// <exception cref="IOException">It could not be done, and all is as it was.</exception>
        /// <exception cref="UnauthorizedAccessException">The same.</exception>
        public static void Write(string place, byte[] file, bool isAwaited)
        {
            string unfinished = place + UNFINISHED;
            try
            {
                using (var stream = new FileStream(unfinished, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(file, 0, file.Length);
                    stream.Flush(isAwaited);
                }

                Put(unfinished, place);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                DeleteIfPossible(unfinished);
                throw;
            }
        }

        private static void Put(string file, string place)
        {
            if (!File.Exists(place))
            {
                File.Move(file, place);
            }
            else if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            {
                File.Replace(file, place, null);
            }
            else
            {
                PutOnWindows(file, place);
            }
        }

        // There File.Replace takes the old one away first, and for a moment there is none.
        private static void PutOnWindows(string file, string place)
        {
            for (int attempt = 1; !MoveFileEx(file, place, REPLACES); attempt++)
            {
                int problem = Marshal.GetLastWin32Error();
                if (attempt == TRIES)
                {
                    throw new IOException(new Win32Exception(problem).Message);
                }

                Thread.Sleep(WAIT);
            }
        }

        // Why the file could not be written counts, and not that something of it is left.
        private static void DeleteIfPossible(string place)
        {
            try
            {
                File.Delete(place);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
            }
        }

        [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MoveFileEx(string from, string to, int flags);
    }
}

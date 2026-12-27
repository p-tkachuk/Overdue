using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Overdue.Flow
{
    /// <summary>
    /// Puts a file in the place of another in one step: whoever looks finds the old one or the new one, and never none.
    /// </summary>
    internal static class FileSwap
    {
        private const int REPLACES = 1;

        // Windows refuses it while another program has the old file open, as one that looks for viruses does for a
        // moment. So it is tried for about a quarter of a second, with so many milliseconds between two tries.
        private const int TRIES = 20;
        private const int WAIT = 10;

        /// <param name="file">In the same folder. It is gone from there afterwards.</param>
        /// <param name="place">Where there may be a file already.</param>
        /// <exception cref="IOException">It could not be done, and both are as they were.</exception>
        /// <exception cref="UnauthorizedAccessException">The same.</exception>
        public static void Put(string file, string place)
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

        [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MoveFileEx(string from, string to, int flags);
    }
}

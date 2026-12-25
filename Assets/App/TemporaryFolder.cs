using System;
using System.IO;

namespace Overdue.App
{
    /// <summary>A folder of ours for files that nobody needs once the program has ended.</summary>
    internal sealed class TemporaryFolder
    {
        public TemporaryFolder(string place)
        {
            Place = place;
        }

        public string Place { get; }

        /// <summary>
        /// Deletes the files that are left in it, as those of a program that was ended before it could clear up. What
        /// another program has open stays. The folder itself need not be there.
        /// </summary>
        public void Empty()
        {
            try
            {
                foreach (string file in Directory.GetFiles(Place))
                {
                    Delete(file);
                }
            }
            catch (Exception wrong) when (wrong is IOException || wrong is UnauthorizedAccessException)
            {
                // It is not there, or not ours to read: then there is nothing to clear up.
            }
        }

        private static void Delete(string file)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception wrong) when (wrong is IOException || wrong is UnauthorizedAccessException)
            {
                // Somebody has it open. The next time that the program begins it goes.
            }
        }
    }
}

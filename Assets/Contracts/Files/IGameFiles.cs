using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>
    /// The installed game's files, which are only read through this. May be asked from any thread.
    /// Kept by the part Files; asked by every part that reads a kind of file.
    /// </summary>
    public interface IGameFiles
    {
        /// <summary>The folder they are in.</summary>
        string Folder { get; }

        /// <summary>
        /// Reads a file by its path as the game's data writes it, in any case. Nobody writes into what it gives.
        /// </summary>
        /// <returns>Whether there is such a file.</returns>
        bool TryRead(string path, out byte[] file);

        /// <summary>
        /// Where a file lies on the disk by itself, for what has to be played from there, such as music.
        /// </summary>
        /// <returns>False for a file that is only in an archive, and for none.</returns>
        bool TryFind(string path, out string place);

        /// <summary>The paths of the files right in a folder that end like this, sorted.</summary>
        IReadOnlyList<string> List(string folder, string ending);

        /// <summary>The paths of the folders right in a folder, sorted.</summary>
        IReadOnlyList<string> Folders(string folder);
    }
}

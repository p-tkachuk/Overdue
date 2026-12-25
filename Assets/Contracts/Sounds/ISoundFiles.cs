using System.IO;

namespace Overdue.Sounds
{
    /// <summary>
    /// The game's sound files. May be asked from any thread. Kept by the part Sounds; asked by the keeping of decoded
    /// things (<c>IKept</c>), from which this part and others then have the sounds.
    /// </summary>
    public interface ISoundFiles
    {
        /// <summary>Reads the sound of a name as the game's data writes it.</summary>
        /// <returns>Null when there is none.</returns>
        /// <exception cref="InvalidDataException">Its file cannot be read.</exception>
        Sound Read(string name);
    }
}

using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The game's save files, whose content is written byte for byte as the game does. Kept by the part Saves; asked by
    /// Play.
    /// </summary>
    public interface ISaves
    {
        /// <exception cref="System.IO.InvalidDataException">The file is no save, or a broken one.</exception>
        ISave Read(byte[] file);

        /// <summary>The save of a story as it stands, whether or not it began with one.</summary>
        byte[] Write(Story story, Level level, string comment);
    }

    /// <summary>A save as read. What it makes is new each time.</summary>
    public interface ISave
    {
        string MapName { get; }

        string Comment { get; }

        Story Story();
    }
}

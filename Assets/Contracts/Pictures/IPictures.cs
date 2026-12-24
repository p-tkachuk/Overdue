using System.IO;

namespace Overdue.Pictures
{
    /// <summary>
    /// The game's picture files. May be asked from any thread. Kept by the part Pictures; asked by the keeping of
    /// decoded things (<c>IKept</c>), by those that draw pictures and letters, and by those that keep saves and
    /// photographs.
    /// </summary>
    public interface IPictures
    {
        /// <summary>
        /// What is shown on a wall or a figure whose picture is missing or broken. Always the same object. It repeats,
        /// and is drawn in squares and not smoothly.
        /// </summary>
        Picture Missing { get; }

        /// <summary>Reads the picture of a name, such as "textures/bricks/wall" or "graphics/menu/pause.tga".</summary>
        /// <returns>Null when there is none.</returns>
        /// <exception cref="InvalidDataException">Its file cannot be read.</exception>
        Picture Read(string name);

        /// <summary>
        /// Reads a file that the caller has: one that is asked for by exactly its ending, such as a font, or that is
        /// not in the game's folder, such as a photograph.
        /// </summary>
        /// <param name="path">Its ending tells what the content leaves open.</param>
        /// <exception cref="InvalidDataException">It cannot be read.</exception>
        Picture Decode(string path, byte[] file);

        /// <summary>The file of a picture as the game keeps those of saves and photographs: a TGA.</summary>
        byte[] Write(Picture picture);
    }
}

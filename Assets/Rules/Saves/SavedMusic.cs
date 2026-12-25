using System.IO;

namespace Overdue.Saves
{
    /// <summary>The block that names the music that plays. There is none when none plays.</summary>
    internal static class SavedMusic
    {
        /// <param name="content">Null when there is no block.</param>
        /// <returns>Null when none plays.</returns>
        /// <exception cref="InvalidDataException">The name goes beyond the end of the block.</exception>
        public static string Read(Piece? content) => content is Piece there ? new PieceReader(there).Text() : null;

        /// <summary>The block with its head.</summary>
        public static byte[] Write(string name) => new BlockBuilder().Text(name).ToBlock(BlockKinds.MUSIC);
    }
}

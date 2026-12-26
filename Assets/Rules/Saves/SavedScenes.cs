using System.Collections.Generic;
using System.Linq;

namespace Overdue.Saves
{
    /// <summary>
    /// The block that names the scenes that play beside the game: their names one behind the other, each with a 0 at
    /// its end. It is one of the dialogs', but the scenes are the level's.
    /// </summary>
    internal static class SavedScenes
    {
        /// <param name="blocks">Those of a save. Others that are among them do not count.</param>
        /// <returns>None when there is no such block.</returns>
        public static IReadOnlyList<string> Read(IReadOnlyList<Block> blocks)
        {
            var names = new List<string>();
            foreach (Block block in blocks.Where(block => block.Is(BlockKinds.AMBIENT_SCENES)).Take(1))
            {
                Piece left = block.Content;
                while (left.Length > 0)
                {
                    string name = left.EndedText();
                    names.Add(name);

                    // The last one can be without its 0.
                    left = name.Length < left.Length ? left.From(name.Length + 1) : left.From(left.Length);
                }
            }

            return names;
        }

        /// <summary>The block with its head.</summary>
        public static byte[] Write(IEnumerable<string> names)
        {
            var block = new BlockBuilder();
            foreach (string name in names)
            {
                block.Ended(name);
            }

            return block.ToBlock(BlockKinds.AMBIENT_SCENES);
        }
    }
}

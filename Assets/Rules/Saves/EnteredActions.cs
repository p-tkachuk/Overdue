using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the table of what can happen, in which the numbers of the <see cref="Deeds"/> are places. It comes from the
    /// installed copy.
    /// </summary>
    internal static class EnteredActions
    {
        /// <summary>The name of the texts in the copy.</summary>
        public const string TABLE = "SaveActions";

        private const char END_OF_TEXT = '\0';

        // How a text begins that names an action.
        private static readonly string[] BEGINNINGS = { "THINK_", "USE_", "TOUCH_", "BLOCKED_", "INVALID_" };

        /// <param name="table">Texts, each with one or more zeros behind it.</param>
        /// <returns>The block with its head.</returns>
        public static byte[] Make(byte[] table)
        {
            string[] texts = GameText.ENCODING.GetString(table)
                .Split(new[] { END_OF_TEXT }, StringSplitOptions.RemoveEmptyEntries);
            var actions = new List<(string Part, string Name)>();
            for (int index = 0; index < texts.Length; index++)
            {
                if (BEGINNINGS.Any(beginning => texts[index].StartsWith(beginning, StringComparison.Ordinal)))
                {
                    actions.Add((index > 0 ? texts[index - 1] : string.Empty, texts[index]));
                }
            }

            BlockBuilder block = new BlockBuilder().Whole(actions.Count);
            foreach ((string part, string name) in actions)
            {
                block.Text(part).Text(name);
            }

            return block.ToBlock(BlockKinds.DEEDS);
        }
    }
}

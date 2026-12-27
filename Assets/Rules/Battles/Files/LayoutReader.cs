using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Overdue.Basics;

namespace Overdue.Battles
{
    /// <summary>Reads a layout: parts it into its blocks, and each of them into its keys and values.</summary>
    internal static class LayoutReader
    {
        private const string COMMENT = "//";
        private const char BLOCK_START = '{';
        private const char BLOCK_END = '}';

        /// <exception cref="System.IO.InvalidDataException">The layout is broken.</exception>
        public static BattleLayout Read(string file)
        {
            var text = new BattleFileText(WithoutComments(file));
            var blocks = new List<Block>();
            for (text.SkipBlanks(); !text.IsAtEnd; text.SkipBlanks())
            {
                int line = text.Line;
                if (!text.TryTake(BLOCK_START))
                {
                    throw text.Broken("something stands outside the blocks");
                }

                blocks.Add(new LayoutBlockReader(ReadWords(text), line).Read());
            }

            FormatGuard.Require(blocks.Any(block => block.Kind == BlockKind.Arena), "it has no arena.");
            return new BattleLayout(blocks);
        }

        /// <summary>
        /// Leaves the braces that begin a block, since a comment does not hide them: in some files the first block
        /// begins at the end of one.
        /// </summary>
        private static string WithoutComments(string file)
        {
            var shown = new StringBuilder(file.Length);
            foreach (string line in file.Split('\n'))
            {
                int comment = line.IndexOf(COMMENT, StringComparison.Ordinal);
                if (comment < 0)
                {
                    shown.Append(line);
                }
                else
                {
                    shown.Append(line, 0, comment);
                    shown.Append(BLOCK_START, line.Skip(comment).Count(letter => letter == BLOCK_START));
                }

                shown.Append('\n');
            }

            return shown.ToString();
        }

        /// <summary>Takes the rest of a block, with its end.</summary>
        private static Dictionary<string, string> ReadWords(BattleFileText text)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (text.SkipBlanks(); !text.TryTake(BLOCK_END); text.SkipBlanks())
            {
                if (text.IsAtEnd)
                {
                    throw text.Broken("a block has no end");
                }

                if (!text.TryTakeQuoted(out string key))
                {
                    throw text.Broken("something in a block is not in quotes");
                }

                text.SkipBlanksInLine();
                if (!text.TryTakeQuoted(out string value))
                {
                    throw text.Broken($"the key \"{key}\" has no value");
                }

                words[key] = value;
            }

            return words;
        }
    }
}

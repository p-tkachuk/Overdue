using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>What a save begins with, before its blocks.</summary>
    internal sealed class SaveHeader
    {
        private const int MOST_OF_COMMENT = 80;

        // What it has beside its texts.
        private const int SIZE_WITHOUT_TEXTS = 24;

        // The name of a player, which is the same in every save.
        private const string USER = "UserName";

        private static readonly int[] MARKS = { 1004, 988, 432, 38543406 };

        /// <param name="comment">Of a long one only the beginning is kept. Null is none.</param>
        /// <param name="played">In milliseconds.</param>
        public SaveHeader(string comment, long played)
        {
            comment ??= string.Empty;
            Comment = comment.Substring(0, Math.Min(comment.Length, MOST_OF_COMMENT));
            Played = SavedTime.OfPlayed(played);
        }

        private SaveHeader(PieceReader reader)
        {
            foreach (int mark in MARKS)
            {
                FormatGuard.Require(reader.Whole() == mark, "The file does not begin as a save does.");
            }

            // The length of the texts, which they have themselves too.
            reader.Whole();
            Comment = reader.Text();
            reader.Text();
            Played = reader.Whole();

            // A text that is empty in every save.
            reader.Text();
        }

        public string Comment { get; }

        /// <summary>How long the story has been played, in milliseconds.</summary>
        public int Played { get; }

        /// <param name="reader">Stands at the beginning of the file, and afterwards before the first block.</param>
        /// <exception cref="InvalidDataException">It is no save.</exception>
        public static SaveHeader Read(PieceReader reader) => new SaveHeader(reader);

        public byte[] Write()
        {
            var header = new BlockBuilder();
            foreach (int mark in MARKS)
            {
                header.Whole(mark);
            }

            return header.Whole(SIZE_WITHOUT_TEXTS + GameText.ENCODING.GetByteCount(Comment) + USER.Length)
                .Text(Comment).Text(USER).Whole(Played).Text(string.Empty).ToArray();
        }
    }
}

using System;
using System.IO;

namespace Overdue.Saves
{
    /// <summary>What the save of a story alone begins with, before its blocks.</summary>
    internal sealed class StoryHeader
    {
        // The first letters of the file, by which it is told from the save of a level.
        private const string MARK = "ASV2";

        private const int FORM = 1;

        /// <param name="comment">It is kept whole. Null is none.</param>
        /// <param name="played">In milliseconds.</param>
        /// <param name="written">By the clock on the wall, in UTC.</param>
        public StoryHeader(string comment, string line, long played, DateTime written)
        {
            Comment = comment ?? string.Empty;
            Line = line;
            Played = SavedTime.OfPlayed(played);
            Written = written;
        }

        public string Comment { get; }

        /// <summary>See <see cref="ISave.Line"/>.</summary>
        public string Line { get; }

        /// <summary>How long the story has been played, in milliseconds.</summary>
        public int Played { get; }

        /// <summary>When the save was written, in UTC.</summary>
        public DateTime Written { get; }

        /// <summary>Whether an unpacked file is the save of a story alone, and not of a level.</summary>
        public static bool IsIn(byte[] plain) =>
            plain.Length >= MARK.Length && new Piece(plain, 0, MARK.Length).Text() == MARK;

        /// <param name="reader">
        /// Stands at the beginning of a file for which <see cref="IsIn"/> is true, and afterwards before the first
        /// block.
        /// </param>
        /// <exception cref="InvalidDataException">The file is broken.</exception>
        public static StoryHeader Read(PieceReader reader)
        {
            reader.Take(MARK.Length);
            int form = reader.Whole();
            if (form != FORM)
            {
                throw new InvalidDataException($"The save of a story has the form {form}, which nobody knows.");
            }

            int played = reader.Whole();
            DateTime written = TimeOf(reader.Long());
            string comment = reader.Text();
            return new StoryHeader(comment, reader.Text(), played, written);
        }

        public byte[] Write() => new BlockBuilder().Letters(MARK).Whole(FORM).Whole(Played)
            .Long(Written.ToFileTimeUtc()).Text(Comment).Text(Line).ToArray();

        private static DateTime TimeOf(long time)
        {
            try
            {
                return DateTime.FromFileTimeUtc(time);
            }
            catch (ArgumentOutOfRangeException error)
            {
                throw new InvalidDataException($"The save was written at a time that cannot be: {time}.", error);
            }
        }
    }
}

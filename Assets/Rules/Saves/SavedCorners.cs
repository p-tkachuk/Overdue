using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>The table of the corners of paths. Who walks has the places of corners in it.</summary>
    internal sealed class SavedCorners
    {
        /// <summary>The size of the row that each corner has.</summary>
        public const int ROW_SIZE = 44;

        private const int HEAD_SIZE = 8;

        // In a row.
        private const int IS_USED = 0;
        private const int ENTITY = 4;

        private readonly Piece rows;
        private readonly int count;

        /// <exception cref="System.IO.InvalidDataException">It has not the size for its count.</exception>
        public SavedCorners(Piece content)
        {
            FormatGuard.Require(content.Length >= HEAD_SIZE, "In the save the table of corners has no head.");
            count = content.Whole(0);
            rows = content.From(HEAD_SIZE);
            FormatGuard.Require(rows.Length == (long)count * ROW_SIZE, "The table of corners has not its size.");
        }

        /// <summary>A table without any corner, for a save that has no table.</summary>
        public static SavedCorners None => new SavedCorners(new Piece(new byte[HEAD_SIZE], 0, HEAD_SIZE));

        /// <summary>The number of a corner's entity; null when the table has none there, or it is not used.</summary>
        /// <param name="place">From 0 on.</param>
        public int? NumberOf(int place)
        {
            if (place < 0 || place >= count || rows.Whole(place * ROW_SIZE + IS_USED) == 0)
            {
                return null;
            }

            return rows.Whole(place * ROW_SIZE + ENTITY);
        }

        /// <summary>
        /// The place of a corner in the table, from 0 on; null for one that is not there, or not used.
        /// </summary>
        /// <param name="number">That of the corner's entity.</param>
        public int? PlaceOf(int number)
        {
            for (int place = 0; place < count; place++)
            {
                if (NumberOf(place) == number)
                {
                    return place;
                }
            }

            return null;
        }
    }
}

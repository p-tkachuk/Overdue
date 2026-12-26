using System;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>A row of the table of plumes, see <see cref="SavedPlumes"/>.</summary>
    internal readonly struct PlumeRow
    {
        public const int SIZE = 132;

        // Where it has what.
        private const int MARK = 0;
        private const int SIZE_AGAIN = 4;
        private const int PATH = 8;
        private const int SOURCE = 88;
        private const int NUMBER = 92;
        private const int SPOT = 96;
        private const int ALWAYS_NONE = 112;
        private const int MILLISECONDS = 116;

        private const int PATH_SIZE = 80;
        private const int SPOT_SIZE = 12;

        // What stands in every row.
        private const int THE_MARK = -1245921232;
        private const int NONE = -1;

        // The text for one that comes out of no spot.
        private const string NO_SPOT = "null";

        private const double MILLISECONDS_OF_SECOND = 1000;

        private readonly Piece row;

        public PlumeRow(Piece row)
        {
            this.row = row;
        }

        /// <summary>The number of the entity that it streams out of.</summary>
        public int Source => row.Whole(SOURCE);

        public Plume Read() => new Plume(PlumePath.NameIn(row.Field(PATH, PATH_SIZE)), Spot, row.Whole(NUMBER))
        {
            Seconds = Seconds,
        };

        /// <summary>Whether it is about a plume like this one, however long that has streamed.</summary>
        public bool IsAbout(Plume plume) =>
            row.Whole(NUMBER) == plume.Number && Spot == NameOf(plume.Spot)
            && PlumePath.Of(PlumePath.NameIn(row.Field(PATH, PATH_SIZE))) == PlumePath.Of(plume.Script);

        /// <summary>The same row for a plume that it is about.</summary>
        public byte[] With(Plume plume)
        {
            byte[] written = row.Copy();
            if (plume.Seconds != Seconds)
            {
                new Draft(written, 0).Whole(MILLISECONDS, MillisecondsOf(plume));
            }

            return written;
        }

        /// <summary>A new row.</summary>
        /// <param name="source">The number of the entity that the plume streams out of.</param>
        public static byte[] Make(Plume plume, int source)
        {
            var written = new byte[SIZE];
            var draft = new Draft(written, 0);
            draft.Whole(MARK, THE_MARK);
            draft.Whole(SIZE_AGAIN, SIZE);
            draft.Field(PATH, PATH_SIZE, PlumePath.Of(plume.Script));
            draft.Whole(SOURCE, source);
            draft.Whole(NUMBER, plume.Number);
            draft.Field(SPOT, SPOT_SIZE, NameOf(plume.Spot) ?? NO_SPOT);
            draft.Whole(ALWAYS_NONE, NONE);
            draft.Whole(MILLISECONDS, MillisecondsOf(plume));
            return written;
        }

        // Null for none.
        private string Spot => row.Field(SPOT, SPOT_SIZE) is string spot && spot != NO_SPOT ? NameOf(spot) : null;

        private float Seconds => (float)(row.Whole(MILLISECONDS) / MILLISECONDS_OF_SECOND);

        private static int MillisecondsOf(Plume plume) =>
            Words.CutOff(Math.Round(plume.Seconds * MILLISECONDS_OF_SECOND));

        // An empty name is as good as none.
        private static string NameOf(string spot) => string.IsNullOrEmpty(spot) ? null : spot;
    }
}

using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>The first block of a save: the name of the map, and how its lamps shine.</summary>
    internal sealed class SavedLamps
    {
        // Behind the two names there is something, then a row of fields, those of the lamps from one of them on, and
        // then something more.
        private const int BEFORE_FIELDS = 1372;
        private const int FIELDS = 1096;
        private const int FIELD_SIZE = 256;
        private const int FIRST_LAMP = 1031;
        private const int BEHIND_FIELDS = 24;
        private const int LAMPS = FIELDS - FIRST_LAMP;

        // How a lamp shines that is out.
        private const string DARK = "a";

        private readonly Piece lamps;

        /// <exception cref="System.IO.InvalidDataException">It has not the size that it has to have.</exception>
        public SavedLamps(Piece content)
        {
            var reader = new PieceReader(content);
            MapName = reader.Text();

            // The same name again.
            reader.Text();
            reader.Take(BEFORE_FIELDS);
            lamps = reader.Take(FIELDS * FIELD_SIZE).From(FIRST_LAMP * FIELD_SIZE);
            reader.Take(BEHIND_FIELDS);
            FormatGuard.Require(reader.IsAtEnd, "In the save there is too much about the map.");
        }

        public string MapName { get; }

        /// <summary>Whether a lamp is out. One that no save has is not.</summary>
        public bool IsOut(int number) =>
            number >= 0 && number < LAMPS && lamps.Field(number * FIELD_SIZE, FIELD_SIZE) == DARK;
    }
}

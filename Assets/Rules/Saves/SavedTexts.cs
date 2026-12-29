using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>
    /// The first block of a save: the name of the map, a clock, and a long row of texts. Of these the sounds that the
    /// level knows and how its lamps shine are of use here.
    /// </summary>
    internal sealed class SavedTexts
    {
        /// <summary>The size of the field that each text has.</summary>
        public const int FIELD_SIZE = 256;

        /// <summary>The sounds have the numbers from 1 to this one.</summary>
        public const int LAST_SOUND = 255;

        /// <summary>How a lamp shines that is out, and how one that is lit and does not flicker.</summary>
        public const string DARK = "a";
        public const string LIT = "m";

        // Behind the two names there is something, in it the clock, then the fields, and then something more.
        private const int CLOCK = 1068;
        private const int BEFORE_FIELDS = 1372;
        private const int FIELDS = 1096;
        private const int BEHIND_FIELDS = 24;

        /// <summary>How many bytes stand behind the two names.</summary>
        public const int SIZE_BEHIND_NAMES = BEFORE_FIELDS + FIELDS * FIELD_SIZE + BEHIND_FIELDS;

        // Which field the sound 0 would have, and the lamp 0 has.
        private const int SOUNDS = 519;
        private const int LAMPS = 1031;

        private readonly Piece content;
        private readonly int fields;

        /// <exception cref="System.IO.InvalidDataException">It has not the size that it has to have.</exception>
        public SavedTexts(Piece content)
        {
            this.content = content;
            var reader = new PieceReader(content);
            MapName = reader.Text();

            // The same name again.
            reader.Text();
            fields = content.Length - FIELDS * FIELD_SIZE - BEHIND_FIELDS;
            BehindNames = fields - BEFORE_FIELDS;
            Clock = BehindNames + CLOCK;
            reader.Take(BEFORE_FIELDS);
            reader.Take(FIELDS * FIELD_SIZE);
            reader.Take(BEHIND_FIELDS);
            FormatGuard.Require(reader.IsAtEnd, "In the save there is too much about the map.");
        }

        public string MapName { get; }

        /// <summary>Where all begins that stands behind the two names.</summary>
        public int BehindNames { get; }

        /// <summary>Where the milliseconds stand that the level has been running, a whole number.</summary>
        public int Clock { get; }

        /// <summary>Whether a lamp is out. One that no save has is not.</summary>
        public bool IsOut(int lamp) => HasLamp(lamp) && TextAt(PlaceOfLamp(lamp)) == DARK;

        public static bool HasLamp(int lamp) => lamp >= 0 && lamp < FIELDS - LAMPS;

        /// <summary>Where the field of a lamp begins that a save has.</summary>
        public int PlaceOfLamp(int lamp) => PlaceOf(LAMPS + lamp);

        /// <summary>Where the field with the name of a sound begins.</summary>
        /// <param name="sound">From 1 to <see cref="LAST_SOUND"/>.</param>
        public int PlaceOfSound(int sound) => PlaceOf(SOUNDS + sound);

        /// <summary>Where a field begins, by its number among all of them, from 0 on.</summary>
        public int PlaceOfField(int field) => PlaceOf(field);

        /// <summary>The text in the field that begins there; empty for none.</summary>
        public string TextAt(int place) => content.Field(place, FIELD_SIZE);

        private int PlaceOf(int field) => fields + field * FIELD_SIZE;
    }
}

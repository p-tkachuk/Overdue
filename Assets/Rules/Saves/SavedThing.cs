using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// Reads and writes lists of things: a name and a count for each, and the values of its own for one that has some.
    /// </summary>
    internal static class SavedThing
    {
        // Says that values come next. Without any there is not even their count.
        private const int VALUES_FOLLOW = -559038737;

        // How many bytes a value of the kind has.
        private const int BYTES = 268;

        /// <param name="to">Gets them.</param>
        /// <exception cref="InvalidDataException">The list is not as it should be, or ends before.</exception>
        public static void ReadAll(PieceReader reader, IList<Thing> to)
        {
            for (int left = reader.Count(); left > 0; left--)
            {
                string name = reader.Text();
                var thing = new Thing(name, reader.Whole());
                if (reader.Passes(VALUES_FOLLOW))
                {
                    ReadValues(reader, thing.Own);
                }

                to.Add(thing);
            }
        }

        public static void WriteAll(BlockBuilder block, ICollection<Thing> things)
        {
            block.Whole(things.Count);
            foreach (Thing thing in things)
            {
                block.Text(thing.Name).Whole(thing.Count);
                if (thing.Own.Count > 0)
                {
                    block.Whole(VALUES_FOLLOW).Whole(thing.Own.Count);
                    foreach (OwnValue value in thing.Own)
                    {
                        Write(block, value);
                    }
                }
            }
        }

        private static void ReadValues(PieceReader reader, IList<OwnValue> to)
        {
            for (int left = reader.Count(); left > 0; left--)
            {
                var kind = (OwnKind)reader.Whole();
                string key = reader.Text();
                to.Add(kind switch
                {
                    OwnKind.Whole => new OwnValue(key, reader.Whole()),
                    OwnKind.Number => new OwnValue(key, reader.Number()),
                    OwnKind.Text => new OwnValue(key, reader.Text()),
                    OwnKind.Bytes => new OwnValue(key, reader.Whole(), reader.Take(BYTES).Copy()),
                    _ => throw new InvalidDataException("A value of a thing in the save is of no known kind."),
                });
            }
        }

        private static void Write(BlockBuilder block, OwnValue value)
        {
            block.Whole((int)value.Kind).Text(value.Key);
            switch (value.Kind)
            {
                case OwnKind.Whole:
                    block.Whole(value.Whole);
                    break;
                case OwnKind.Number:
                    block.Number(value.Number);
                    break;
                case OwnKind.Text:
                    block.Text(value.Text);
                    break;
                case OwnKind.Bytes:
                    // Nothing but their number can be read again, so there are always as many.
                    byte[] bytes = (byte[])value.Bytes?.Clone() ?? Array.Empty<byte>();
                    Array.Resize(ref bytes, BYTES);
                    block.Whole(value.Whole).Bytes(bytes);
                    break;
            }
        }
    }
}

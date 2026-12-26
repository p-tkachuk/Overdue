using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>Reads the commands of a switch, whose places say which of them hangs on which.</summary>
    internal static class SwitchReader
    {
        private const ulong FIRST = 1;

        // The commands right below one have four times its place, and one of these more.
        private const ulong BELOW = 4;
        private const ulong HELD = 1;
        private const ulong OTHERWISE = 2;
        private const ulong FOLLOWS = 3;

        /// <summary>Reads all of a switch that stands behind its number, but for the letter at its end.</summary>
        /// <exception cref="InvalidDataException">It is broken.</exception>
        public static SwitchEntry Read(FileBytes file, int number)
        {
            var first = new List<SwitchCommand>();

            // Each one by its place, with the row in which it stands.
            var all = new Dictionary<ulong, (SwitchCommand Command, IList<SwitchCommand> Row)>();
            for (ulong place = file.ULong(); place != 0; place = file.ULong())
            {
                SwitchCommand command = Command(file);
                IList<SwitchCommand> row = place == FIRST ? first : RowOf(place, all);
                FormatGuard.Require(all.TryAdd(place, (command, row)), "Two commands of a switch have one place.");
                row.Add(command);
            }

            return new SwitchEntry(number, first);
        }

        private static SwitchCommand Command(FileBytes file)
        {
            var kind = (CommandKind)file.Byte();
            FormatGuard.Require(kind <= CommandKind.Last, "A command is of no known kind.");
            string text = file.Text();
            IReadOnlyList<Operand> values = OperandReader.Values(file);
            return new SwitchCommand(kind, text, values, OperandReader.Expression(file));
        }

        // What one hangs on or follows stands before it.
        private static IList<SwitchCommand> RowOf(
            ulong place, Dictionary<ulong, (SwitchCommand Command, IList<SwitchCommand> Row)> all)
        {
            if (all.TryGetValue(place / BELOW, out var above))
            {
                CommandKind kind = above.Command.Kind;
                switch (place % BELOW)
                {
                    case FOLLOWS:
                        return above.Row;
                    case HELD when kind == CommandKind.If || kind == CommandKind.While:
                        return above.Command.Held;
                    case OTHERWISE when kind == CommandKind.If:
                        return above.Command.Otherwise;
                }
            }

            throw new InvalidDataException($"No command can be at the place {place}.");
        }
    }
}

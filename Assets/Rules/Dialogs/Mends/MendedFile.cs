using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>What was read from a file of dialogs, in the hands of those who mend it before it is used.</summary>
    internal sealed class MendedFile
    {
        private const int IN_A_BANK = 10_000;

        private readonly List<Entry> read;

        /// <param name="name">That of the file.</param>
        /// <param name="read">All that was read from it, in which the mends are made.</param>
        public MendedFile(string name, List<Entry> read)
        {
            Name = name;
            this.read = read;
        }

        public string Name { get; }

        public IEnumerable<SwitchEntry> Switches => read.OfType<SwitchEntry>();

        public bool Is(string file) => string.Equals(Name, file, StringComparison.OrdinalIgnoreCase);

        public bool Has(int bank, int number) => Find(bank, number) >= 0;

        /// <summary>Null when there is no switch of the number.</summary>
        public SwitchEntry Switch(int bank, int number) => EntryAt(bank, number) as SwitchEntry;

        /// <summary>Null when there is no window of the number.</summary>
        public WindowEntry Window(int bank, int number) => EntryAt(bank, number) as WindowEntry;

        /// <summary>Puts a switch into the file, in place of the entry that has the number.</summary>
        public void Put(int bank, int number, params SwitchCommand[] commands)
        {
            var entry = new SwitchEntry(bank * IN_A_BANK + number, commands.ToList());
            int index = Find(bank, number);
            if (index < 0)
            {
                read.Add(entry);
            }
            else
            {
                read[index] = entry;
            }
        }

        /// <summary>
        /// Puts other commands in place of those of a switch, wherever they hang. Without that switch nothing changes.
        /// </summary>
        /// <param name="change">Gets each command once all that it holds is changed.</param>
        public void Change(int bank, int number, Func<SwitchCommand, IEnumerable<SwitchCommand>> change)
        {
            if (Switch(bank, number) is SwitchEntry entry)
            {
                Change(entry, change);
            }
        }

        /// <summary>The same for a switch that is in the file.</summary>
        public void Change(SwitchEntry entry, Func<SwitchCommand, IEnumerable<SwitchCommand>> change) =>
            Put(entry.Number / IN_A_BANK, entry.Number % IN_A_BANK,
                entry.Commands.SelectMany(one => one.Changed(change)).ToArray());

        private Entry EntryAt(int bank, int number)
        {
            int index = Find(bank, number);
            return index < 0 ? null : read[index];
        }

        private int Find(int bank, int number) => read.FindIndex(one => one.Number == bank * IN_A_BANK + number);
    }
}

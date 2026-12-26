using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>Reads a file of dialogs.</summary>
    internal static class FileReader
    {
        // Its first number, and those that stand before the windows and before the switches.
        private const uint HEAD = 0x13D;
        private const uint WINDOWS = 0xFFFFFFFF;
        private const uint SWITCHES = 0xFFFFFFFE;

        /// <returns>Its windows and then its switches, in its order.</returns>
        /// <exception cref="InvalidDataException">It is broken.</exception>
        public static List<Entry> Read(byte[] file)
        {
            var bytes = new FileBytes(file);
            var entries = new List<Entry>();
            FormatGuard.Require(bytes.UInt() == HEAD && bytes.UInt() == WINDOWS, "It has another head.");
            for (int number = bytes.Entry(); number != 0; number = bytes.Entry())
            {
                entries.Add(WindowReader.Read(bytes, number));
            }

            FormatGuard.Require(bytes.UInt() == SWITCHES, "No switches come behind its windows.");
            for (int number = bytes.Entry(); number != 0; number = bytes.Entry())
            {
                entries.Add(SwitchReader.Read(bytes, number));
                FormatGuard.Require(bytes.Byte() == WindowReader.END, "A switch has no end.");
            }

            return entries;
        }
    }
}

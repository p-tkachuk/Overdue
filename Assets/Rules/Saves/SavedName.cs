using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>The name of a number or a text of the dialogs, as it stands in a file.</summary>
    internal static class SavedName
    {
        /// <summary>How many bytes it has. At least one 0 is among them.</summary>
        public const int SIZE = 40;

        /// <summary>A name as a file has it, with zeros behind it. Of a long one only the beginning is there.</summary>
        public static byte[] Write(string name)
        {
            var field = new byte[SIZE];
            new Draft(field, 0).Field(0, SIZE, name);
            return field;
        }

        /// <summary>What is read when a name was written.</summary>
        public static string AsRead(string name) => GameText.ReadFixed(Write(name), 0, SIZE);
    }
}

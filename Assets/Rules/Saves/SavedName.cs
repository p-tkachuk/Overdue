using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Names as they stand in a file, those of the dialogs' numbers and texts above all.</summary>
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

        /// <summary>
        /// A name of any length in the letters that a file has. Others become some of these, also a digit or a quote.
        /// </summary>
        /// <param name="name">Null is as good as an empty one.</param>
        public static string InLettersOfFile(string name) =>
            GameText.ENCODING.GetString(GameText.ENCODING.GetBytes(name ?? string.Empty));

        /// <summary>What is read when a name was written.</summary>
        public static string AsRead(string name) => GameText.ReadFixed(Write(name), 0, SIZE);
    }
}

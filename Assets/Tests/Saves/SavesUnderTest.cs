using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class SavesUnderTest
    {
        /// <summary>Where the data of the installed copy would lie.</summary>
        public const string FOLDER = "D:\\Games\\Made Up\\data";

        public static ISaves Create(PartsForSaves parts) =>
            new SaveFiles(
                parts.Kinds, parts.Lights, parts.Weathers, parts.Collision, parts.Animations, parts.Keys, parts.Texts,
                parts.Records, parts.Bugs, parts.Devices, FOLDER);
    }
}

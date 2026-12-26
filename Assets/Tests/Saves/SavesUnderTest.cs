using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class SavesUnderTest
    {
        public static ISaves Create(PartsForSaves parts) =>
            new SaveFiles(
                parts.Kinds, parts.Lights, parts.Weathers, parts.Collision, parts.Animations, parts.Keys, parts.Texts,
                parts.Records, parts.Bugs, parts.Devices);
    }
}

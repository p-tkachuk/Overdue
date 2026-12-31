using Overdue.Files;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Settings;

namespace Overdue.Tests
{
    internal static class MapsUnderTest
    {
        public static IMaps Create(
            IGameFiles files, IGameTexts texts, IKept<Picture> pictures, Choices choices = null) =>
            new MapFiles(files, texts, pictures, choices);
    }
}

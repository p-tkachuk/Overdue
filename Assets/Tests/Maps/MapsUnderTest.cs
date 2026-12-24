using Overdue.Files;
using Overdue.Maps;
using Overdue.Pictures;

namespace Overdue.Tests
{
    internal static class MapsUnderTest
    {
        public static IMaps Create(IGameFiles files, IGameTexts texts, IKept<Picture> pictures) =>
            new MapFiles(files, texts, pictures);
    }
}

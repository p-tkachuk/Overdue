using Overdue.Files;

namespace Overdue.Tests
{
    internal static class FilesUnderTest
    {
        public static IGameFiles Open(string folder) => new GameFiles(folder);
    }
}

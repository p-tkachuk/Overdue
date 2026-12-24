using Overdue.Pictures;

namespace Overdue.Tests
{
    internal static class PicturesUnderTest
    {
        /// <summary>Files that are added later have to be found too.</summary>
        public static IPictures Create(MadeUpFiles files, MadeUpTables tables) => new PictureFiles(files, tables);
    }
}

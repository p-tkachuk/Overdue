using Overdue.Saves;

namespace Overdue.Flow
{
    /// <summary>A save as it was read, and where the photographs of its story lie.</summary>
    internal sealed class FoundSave
    {
        /// <param name="path">The one of its file.</param>
        /// <param name="isOurs">Whether it was found in the folder of the program, and not in the game's.</param>
        public FoundSave(ISave save, string path, bool isOurs)
        {
            Save = save;
            IsOurs = isOurs;
            PhotographFolder = save.Line == null
                ? SavePath.OfPhotographs(path) : SavePath.OfPhotographsOfStory(path);
        }

        public ISave Save { get; }

        /// <summary>Whether it is in the folder of the program. Then only what lies there belongs to it.</summary>
        public bool IsOurs { get; }

        /// <summary>
        /// The path of the folder with its photographs, in the same one of the two; null for a save that never has any.
        /// The folder need not be there.
        /// </summary>
        public string PhotographFolder { get; }
    }
}

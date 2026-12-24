using Overdue.Files;

namespace Overdue.Pictures
{
    /// <summary>Finds the file that a name in the game's data means, whatever ending the name has.</summary>
    internal sealed class PictureFinder
    {
        // A dot and three characters.
        private const int ENDING_LENGTH = 4;

        // Where files share a name, the first of these is the one.
        private static readonly string[] ENDINGS = { ".tga", ".pcx", ".png", ".bmp", ".jpg", ".atd" };

        private readonly IGameFiles files;

        public PictureFinder(IGameFiles files)
        {
            this.files = files;
        }

        /// <returns>Whether there is one.</returns>
        public bool TryFind(string name, out string path, out byte[] file)
        {
            string bare = WithoutEnding(name);
            foreach (string ending in ENDINGS)
            {
                path = bare + ending;
                if (files.TryRead(path, out file))
                {
                    return true;
                }
            }

            path = null;
            file = null;
            return false;
        }

        private static string WithoutEnding(string name)
        {
            int dot = name.Length - ENDING_LENGTH;
            bool hasEnding = dot >= 0 && name[dot] == '.' && name.IndexOfAny(new[] { '/', '\\' }, dot) < 0;
            return hasEnding ? name.Substring(0, dot) : name;
        }
    }
}

using Overdue.Files;
using Overdue.Pictures;

namespace Overdue.Maps
{
    /// <summary>What the pictures of a map are like, as far as it matters for the faces that show them.</summary>
    internal sealed class MapPictures
    {
        private const string FOLDER = "textures/";

        private readonly IKept<Picture> pictures;
        private readonly CutOutPictures cutOut;

        public MapPictures(IKept<Picture> pictures, CutOutPictures cutOut)
        {
            this.pictures = pictures;
            this.cutOut = cutOut;
        }

        /// <summary>The name of a picture with its folder, from the one that a map writes.</summary>
        public static string NameOf(string written) => FOLDER + written.Replace('\\', '/');

        /// <summary>Whether a picture is cut out along its alpha.</summary>
        public bool IsCutOut(string name) => cutOut.Contains(name);

        /// <summary>Whether a picture has alpha. One that is missing has none.</summary>
        public bool HasAlpha(string name) => pictures.Get(name)?.HasAlpha ?? false;

        /// <summary>Whether nothing of a picture can be seen.</summary>
        public bool IsInvisible(string name) => pictures.Get(name)?.IsInvisible ?? false;
    }
}

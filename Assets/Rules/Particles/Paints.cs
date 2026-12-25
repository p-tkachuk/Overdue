using System.Collections.Generic;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>What the patches of a level are drawn with. Those that are alike get the same.</summary>
    internal sealed class Paints
    {
        private readonly IKept<Picture> pictures;
        private readonly Dictionary<(Picture, PatchBlend, PatchDepth, bool), PatchPaint> paints =
            new Dictionary<(Picture, PatchBlend, PatchDepth, bool), PatchPaint>();

        public Paints(IKept<Picture> pictures)
        {
            this.pictures = pictures;
        }

        /// <returns>Null when there is no such picture.</returns>
        public PatchPaint Of(string name, PatchBlend blend, PatchDepth depth, bool isRepeated)
        {
            Picture picture = name != null ? pictures.Get(name) : null;
            if (picture == null)
            {
                return null;
            }

            (Picture, PatchBlend, PatchDepth, bool) key = (picture, blend, depth, isRepeated);
            if (!paints.TryGetValue(key, out PatchPaint paint))
            {
                paint = new PatchPaint(picture, blend, depth, isRepeated);
                paints.Add(key, paint);
            }

            return paint;
        }

        /// <summary>Lets go of all pictures, as their level is over.</summary>
        public void Clear() => paints.Clear();
    }
}

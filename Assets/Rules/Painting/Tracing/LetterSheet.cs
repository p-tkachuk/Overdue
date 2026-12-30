using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// A picture of letters as it is shown: that of the game, or the finer one that is traced from it when the player has
    /// chosen that. Until that one is there, which nobody waits for, the game's is seen.
    /// </summary>
    internal sealed class LetterSheet
    {
        private readonly Picture sheet;
        private readonly string path;
        private readonly IKept<Picture> traced;
        private readonly Choices choices;

        // Null as long as nobody wanted it, or it is not there yet.
        private Picture finer;

        /// <param name="path">The one by which both pictures are known.</param>
        /// <param name="traced">Those that <see cref="LetterTracer"/> has made.</param>
        public LetterSheet(Picture sheet, string path, IKept<Picture> traced, Choices choices)
        {
            this.sheet = sheet;
            this.path = path;
            this.traced = traced;
            this.choices = choices;
        }

        /// <param name="part">Where the letter begins in the game's picture.</param>
        public void Paint(List<Cutout> to, Vector2 place, Vector2 part, Vector2 size, in Vector4 color)
        {
            Picture shown = choices.HasSmoothPictures ? Finer() : sheet;
            float scale = shown.Width / (float)sheet.Width;
            to.Add(new Cutout(shown, place, place + size, part * scale, (part + size) * scale, color));
        }

        private Picture Finer()
        {
            if (finer != null)
            {
                return finer;
            }

            if (!traced.IsRead(path))
            {
                traced.Ahead(path);
                return sheet;
            }

            return finer = traced.Get(path) ?? sheet;
        }
    }
}

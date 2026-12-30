using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// Finds fonts and pictures by their names, and paints with them. It knows nothing of who asks and what for.
    /// </summary>
    public sealed class Painter : IPainter
    {
        // Where the pictures of letters lie.
        private const string LETTERS = "graphics/fonts/";

        private readonly IKept<Picture> pictures;
        private readonly IKept<Picture> tracedLetters;
        private readonly Choices choices;
        private readonly MovingPictures moving;

        // Those that there are. One that was not found is looked for again.
        private readonly Dictionary<string, IFont> fonts =
            new Dictionary<string, IFont>(StringComparer.OrdinalIgnoreCase);

        // Those of which somebody paints parts by himself, by their paths.
        private readonly Dictionary<string, LetterSheet> sheets =
            new Dictionary<string, LetterSheet>(StringComparer.OrdinalIgnoreCase);

        /// <param name="tracedLetters">
        /// What <see cref="LetterTracer"/> makes of the pictures of letters, by the same paths.
        /// </param>
        /// <param name="choices">They say whether letters are drawn finer.</param>
        /// <param name="dice">For pictures that move by chance.</param>
        public Painter(IKept<Picture> pictures, IKept<Picture> tracedLetters, Choices choices, Dice dice)
        {
            this.pictures = pictures;
            this.tracedLetters = tracedLetters;
            this.choices = choices;
            moving = new MovingPictures(dice);
        }

        public IFont Font(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (fonts.TryGetValue(name, out IFont font))
            {
                return font;
            }

            string path = $"{LETTERS}{name}.pcx";
            Picture picture = pictures.Get(path);
            if (FontSheet.Read(picture, SheetOf(picture, path), name) is FontSheet sheet)
            {
                font = new SheetFont(sheet);
                fonts.Add(name, font);
            }

            return font;
        }

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            Picture picture = pictures.Get(name);
            if (picture == null)
            {
                return false;
            }

            var whole = new Vector2(picture.Width, picture.Height);
            to.Add(new Cutout(
                picture, from, from + (size ?? whole), Vector2.Zero, whole, color, moving.Show(picture)));
            return true;
        }

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size)
        {
            Picture picture = pictures.Get(name);
            if (picture == null || !FrameSquares.IsFrame(picture))
            {
                return false;
            }

            new FrameSquares(picture, moving.Show(picture)).Paint(to, from, size);
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            Picture picture = pictures.Get(name);
            if (picture == null)
            {
                return false;
            }

            if (name.StartsWith(LETTERS, StringComparison.OrdinalIgnoreCase))
            {
                if (!sheets.TryGetValue(name, out LetterSheet sheet))
                {
                    sheet = SheetOf(picture, name);
                    sheets.Add(name, sheet);
                }

                sheet.Paint(to, from, partFrom, size, color ?? Vector4.One);
                return true;
            }

            to.Add(new Cutout(
                picture, from, from + size, partFrom, partFrom + size, color ?? Vector4.One,
                moving.Show(picture)));
            return true;
        }

        public void GoTo(string name, int frame)
        {
            if (pictures.Get(name) is Picture picture)
            {
                moving.Find(picture)?.GoTo(frame);
            }
        }

        public void Advance(float seconds) => moving.Advance(seconds);

        private LetterSheet SheetOf(Picture picture, string path) =>
            new LetterSheet(picture, path, tracedLetters, choices);
    }
}

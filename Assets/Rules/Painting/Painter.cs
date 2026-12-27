using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>
    /// Finds fonts and pictures by their names, and paints with them. It knows nothing of who asks and what for.
    /// </summary>
    public sealed class Painter : IPainter
    {
        private readonly IKept<Picture> pictures;
        private readonly MovingPictures moving;

        // Those that there are. One that was not found is looked for again.
        private readonly Dictionary<string, IFont> fonts =
            new Dictionary<string, IFont>(StringComparer.OrdinalIgnoreCase);

        /// <param name="dice">For pictures that move by chance.</param>
        public Painter(IKept<Picture> pictures, Dice dice)
        {
            this.pictures = pictures;
            moving = new MovingPictures(dice);
        }

        public IFont Font(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (!fonts.TryGetValue(name, out IFont font)
                && FontSheet.Read(pictures.Get($"graphics/fonts/{name}.pcx"), name) is FontSheet sheet)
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
    }
}

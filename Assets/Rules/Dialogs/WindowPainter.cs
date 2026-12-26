using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Paints a window, from its back to its single lines.</summary>
    internal sealed class WindowPainter
    {
        private const string USUAL_FONT = "prochars";
        private const string SPARE_FONT = "_default_font";

        private const string PICTURES = "gameflow/";
        private const string OUTSIDE = "../";

        private const string FRAMES = "graphics/interface/windows/";
        private const string FRAME_ENDING = ".pcx";
        private const string USUAL_FRAME = "default_style";
        private const string NO_FRAME = "null";

        // Letters of the font that stand before a choice.
        private const string MARK = "\u000a";
        private const string MARK_POINTED_AT = "\u000c";

        private static readonly Vector4 WHITE = Vector4.One;
        private static readonly Vector4 BRIGHT = new Vector4(1f, 0.85f, 0.4f, 1f);

        private readonly IPainter painter;

        public WindowPainter(IPainter painter)
        {
            this.painter = painter;
        }

        /// <returns>Null when there is none that could stand for it either.</returns>
        public IFont FontOf(WindowPage page) =>
            painter.Font(page.Font.Length > 0 ? page.Font : USUAL_FONT) ?? painter.Font(SPARE_FONT);

        /// <param name="letters">How many letters of its body are there; null when all are, and the choices.</param>
        /// <param name="pointedAt">The number of the choice that the player points at; null for none.</param>
        public void Paint(List<Cutout> to, WindowPage page, WindowLayout layout, int? letters, int? pointedAt)
        {
            IFont font = layout.Font;
            PaintPictures(to, page, layout);
            font.Flow(to, page.Title, layout.Title, BRIGHT);
            font.Flow(to, page.Body, layout.Body, WHITE, letters ?? int.MaxValue);
            if (letters == null)
            {
                PaintChoices(to, layout, pointedAt);
            }

            PaintFrame(to, page.Style, layout);
            foreach (PagePrint print in page.Prints)
            {
                (painter.Font(print.Font) ?? font).Line(
                    to, print.Text, (int)layout.Corner.X + print.Left, (int)layout.Corner.Y + print.Top,
                    ColorOf(print));
            }
        }

        private void PaintPictures(List<Cutout> to, WindowPage page, WindowLayout layout)
        {
            PagePicture? back = null;
            foreach (PagePicture picture in page.Pictures)
            {
                back ??= picture.IsBehind ? picture : (PagePicture?)null;
            }

            if (back is PagePicture behind)
            {
                PaintPicture(to, behind, layout, layout.Size);
            }
            else if ((page.Traits & WindowTraits.NoBox) == 0)
            {
                to.Add(BoxShades.Paint(layout.Corner, layout.Size, page.Colors));
            }

            foreach (PagePicture picture in page.Pictures)
            {
                if (!picture.IsBehind)
                {
                    PaintPicture(
                        to, picture, layout, picture.Width is int width && picture.Height is int height
                            ? new Vector2(width, height) : (Vector2?)null);
                }
            }
        }

        private void PaintPicture(List<Cutout> to, PagePicture picture, WindowLayout layout, Vector2? size)
        {
            string path = picture.Name.StartsWith(OUTSIDE, StringComparison.Ordinal)
                ? picture.Name.Substring(OUTSIDE.Length) : PICTURES + picture.Name;
            painter.Picture(to, path, layout.Corner + new Vector2(picture.Left, picture.Top), size, WHITE);
        }

        private static void PaintChoices(List<Cutout> to, WindowLayout layout, int? pointedAt)
        {
            foreach (ChoiceRow row in layout.Choices)
            {
                bool isPointedAt = row.Choice.Number == pointedAt;
                layout.Font.Line(to, isPointedAt ? MARK_POINTED_AT : MARK, row.Mark, row.Room.Y, WHITE);
                layout.Font.Flow(to, row.Choice.Text, row.Room, isPointedAt ? BRIGHT : WHITE);
            }
        }

        private void PaintFrame(List<Cutout> to, string style, WindowLayout layout)
        {
            string name = style.Length > 0 ? style : USUAL_FRAME;
            if (!string.Equals(name, NO_FRAME, StringComparison.OrdinalIgnoreCase))
            {
                bool hasEnding = name.EndsWith(FRAME_ENDING, StringComparison.OrdinalIgnoreCase);
                painter.Frame(to, FRAMES + name + (hasEnding ? "" : FRAME_ENDING), layout.Corner, layout.Size);
            }
        }

        // One without any colour is white.
        private static Vector4 ColorOf(PagePrint print) => print.Red + print.Green + print.Blue > 0f
            ? new Vector4(Held(print.Red), Held(print.Green), Held(print.Blue), Held(print.Alpha))
            : new Vector4(1f, 1f, 1f, Held(print.Alpha));

        private static float Held(float share) => Math.Clamp(share, 0f, 1f);
    }
}

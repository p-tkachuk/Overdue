using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// Paints the wide panel under the columns, on which the page of the games tells more of what is chosen: its head,
    /// the place for a picture at its right, and the lines at its left.
    /// </summary>
    internal sealed class GamesSheet
    {
        /// <summary>Where a head stands, and the lines under it.</summary>
        public const int LEFT = 215, LINE_LEFT = 223;

        private const string NOISE = "textures/joey/proc_whitenoise.atd";

        private const int PANEL_LEFT = 208, PANEL_TOP = 255, PANEL_WIDTH = 406, PANEL_HEIGHT = 202;

        // How much higher the head is than its title, where that has its middle and its top, and how far below the
        // height of the title the rest begins.
        private const int HEAD_MORE = 10, TITLE_MIDDLE = 427, TITLE_TOP = 260, REST_TOP = 270;

        // Where the picture is, how far below the height of a title, and where it ends.
        private const int PICTURE_LEFT = 395, PICTURE_WIDTH = 217, PICTURE_TOP = 275, PICTURE_END = 455;

        private const int NOISE_SIZE = 60;

        private const int CURRENT_TOP = 375;

        private static readonly Vector4 HEAD_COLOR = new Vector4(48f, 48f, 48f, 255f) / byte.MaxValue;
        private static readonly Vector4 NOISE_COLOR = new Vector4(255f, 255f, 255f, 153f) / byte.MaxValue;

        private readonly GamesTools tools;

        public GamesSheet(GamesTools tools)
        {
            this.tools = tools;
        }

        /// <summary>Where all that stands under the head begins.</summary>
        public int Top => tools.HeightOf(GamesTools.TITLE_FONT) + REST_TOP;

        private Vector2 PictureFrom =>
            new Vector2(PICTURE_LEFT, tools.HeightOf(GamesTools.TITLE_FONT) + PICTURE_TOP);

        private Vector2 PictureTo => new Vector2(PICTURE_LEFT + PICTURE_WIDTH, PICTURE_END);

        public void PaintPanel(List<Cutout> to) => tools.Panels.Panel(
            to, new Vector2(PANEL_LEFT, PANEL_TOP), new Vector2(PANEL_WIDTH, PANEL_HEIGHT));

        /// <summary>Adds the frame of the place for a picture.</summary>
        public void PaintPicturePlace(List<Cutout> to) =>
            tools.Panels.Panel(to, PictureFrom, PictureTo - PictureFrom);

        /// <param name="title">The name of its text.</param>
        public void PaintHead(List<Cutout> to, string title)
        {
            IFont font = tools.Painter.Font(GamesTools.TITLE_FONT);
            var from = new Vector2(PANEL_LEFT, PANEL_TOP);
            to.Add(new Cutout(from, from + new Vector2(PANEL_WIDTH, (font?.Height ?? 0) + HEAD_MORE), HEAD_COLOR));
            string text = tools.Text(title);
            font?.Line(to, text, TITLE_MIDDLE - font.Width(text) / 2, TITLE_TOP, Vector4.One);
        }

        /// <summary>Adds the noise that is seen where there is no picture.</summary>
        public void PaintNoise(List<Cutout> to)
        {
            (Vector2 from, Vector2 end) = (PictureFrom, PictureTo);
            for (float x = from.X; x < end.X; x += NOISE_SIZE)
            {
                for (float y = from.Y; y < end.Y; y += NOISE_SIZE)
                {
                    var size = new Vector2(Math.Min(NOISE_SIZE, end.X - x), Math.Min(NOISE_SIZE, end.Y - y));
                    tools.Painter.Part(to, NOISE, new Vector2(x, y), Vector2.Zero, size, NOISE_COLOR);
                }
            }
        }

        /// <summary>Adds one of the pictures that menus are made of, over all of the place.</summary>
        public void PaintPicture(List<Cutout> to, string picture) => tools.Painter.Picture(
            to, GamesTools.PathOf(picture), PictureFrom, PictureTo - PictureFrom, Vector4.One);

        /// <summary>Adds the picture of a saved game over all of the place, or noise when there is none, or not yet.</summary>
        public void PaintPicture(List<Cutout> to, Picture picture)
        {
            if (picture == null)
            {
                PaintNoise(to);
            }
            else
            {
                to.Add(new Cutout(picture, PictureFrom, PictureTo, Vector4.One));
            }
        }

        /// <summary>Adds the head of some lines.</summary>
        /// <returns>Where the first one of them has its top.</returns>
        public int Head(List<Cutout> to, string text, int y)
        {
            tools.Write(to, GamesTools.HEAD_FONT, text, LEFT, y, GamesTools.CYAN);
            return y + tools.HeightOf(GamesTools.HEAD_FONT);
        }

        /// <summary>Adds a line that says that there is nothing to tell.</summary>
        public void Line(List<Cutout> to, string text, int y) =>
            tools.Write(to, GamesTools.TEXT_FONT, text, LINE_LEFT, y, Vector4.One);

        /// <summary>Adds lines below each other, each as far as it goes in a width.</summary>
        public void Lines(List<Cutout> to, IEnumerable<string> lines, int y, int width)
        {
            IFont font = tools.Painter.Font(GamesTools.TEXT_FONT);
            if (font == null)
            {
                return;
            }

            foreach (string line in lines)
            {
                font.Cut(to, line, LINE_LEFT, y, width, Vector4.One);
                y += font.Height - 1;
            }
        }

        /// <summary>Adds what game is played.</summary>
        public void PaintCurrent(List<Cutout> to, GamesVisit visit, int width)
        {
            int y = Head(to, tools.Text("CurrentGame"), CURRENT_TOP);
            if (visit.IsInGame)
            {
                Lines(to, visit.Whereabouts, y, width);
            }
            else
            {
                Line(to, tools.Text("NotInAGame"), y);
            }
        }
    }
}

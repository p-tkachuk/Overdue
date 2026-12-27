using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Painting
{
    /// <summary>Paints the high columns of which the player chooses one, and their names.</summary>
    internal sealed class ColumnPainter
    {
        private const string FIRST_PICTURE = PanelLook.FOLDER + "proc_group1.atd";
        private const string SECOND_PICTURE = PanelLook.FOLDER + "proc_group2.atd";
        private const string THIRD_PICTURE = PanelLook.FOLDER + "proc_group3.atd";
        private const string STILL_PICTURE = PanelLook.FOLDER + "fs_procgroup_still.tga";

        // What lies behind a name.
        private const string BAND = PanelLook.FOLDER + "fs_alphasquare.tga";

        // The name of the chosen column, from its top.
        private const int BAND_AT_TOP = 1;
        private const int HEIGHT_AT_TOP = 24;
        private const int NAME_AT_TOP = 5;
        private const float ALPHA_AT_TOP = 0.8f;

        // The name of any other, in its middle.
        private const string MIDDLE_FONT = "_main12";
        private const int HEIGHT_IN_MIDDLE = 64;
        private const float ALPHA_IN_MIDDLE = 0.9f;
        private const float ALPHA_OF_DIM = 64f / byte.MaxValue;

        // Such a name comes and goes: from its least alpha to the whole in so many seconds, and back in as many.
        private const double LEAST_ALPHA = 0.25;
        private const double SECONDS_ONE_WAY = 1.5;

        private readonly IPainter painter;
        private readonly Clock clock;

        public ColumnPainter(IPainter painter, Clock clock)
        {
            this.painter = painter;
            this.clock = clock;
        }

        public void Paint(List<Cutout> to, PanelColumn column, bool hasPicture)
        {
            painter.Frame(to, PanelLook.FrameOf(column.IsChosen), column.From, column.Size);
            if (hasPicture)
            {
                painter.Picture(to, PictureOf(column), column.From, column.Size, Vector4.One);
            }
        }

        public void PaintName(List<Cutout> to, PanelColumn column)
        {
            if (column.IsChosen)
            {
                PaintBand(to, column, BAND_AT_TOP, HEIGHT_AT_TOP, ALPHA_AT_TOP);
                WriteAtTop(to, column);
            }
            else
            {
                PaintBand(
                    to, column, (int)(column.Size.Y / 2f) - HEIGHT_IN_MIDDLE / 2, HEIGHT_IN_MIDDLE, ALPHA_IN_MIDDLE);
                WriteInMiddle(to, column);
            }
        }

        private static string PictureOf(PanelColumn column)
        {
            if (column.IsDim && !column.IsChosen)
            {
                return STILL_PICTURE;
            }

            return column.Picture switch
            {
                0 => FIRST_PICTURE,
                1 => SECOND_PICTURE,
                _ => THIRD_PICTURE,
            };
        }

        /// <param name="top">From the top of the column.</param>
        private void PaintBand(List<Cutout> to, PanelColumn column, int top, int height, float alpha) =>
            painter.Picture(
                to, BAND, column.From + new Vector2(0f, top), new Vector2(column.Size.X, height),
                PanelLook.Faded(Vector4.One, alpha));

        private void WriteAtTop(List<Cutout> to, PanelColumn column)
        {
            if (column.Name != null && painter.Font(PanelLook.THIN_FONT) is IFont font)
            {
                string name = column.Name.Replace('\n', ' ');
                int left = (int)column.From.X + (int)(column.Size.X / 2f) - font.Width(name) / 2;
                font.Line(to, name, left, (int)column.From.Y + NAME_AT_TOP, PanelLook.TEXT_COLOR);
            }
        }

        private void WriteInMiddle(List<Cutout> to, PanelColumn column)
        {
            if (column.Name != null)
            {
                Vector4 color = PanelLook.Faded(PanelLook.TEXT_COLOR, column.IsDim ? ALPHA_OF_DIM : AlphaNow());
                painter.Font(MIDDLE_FONT)?.Middle(
                    to, column.Name, (int)column.From.X, (int)column.From.Y, (int)column.Size.X, (int)column.Size.Y,
                    color);
            }
        }

        // It goes by the time alone, so that all names come and go together.
        private float AlphaNow()
        {
            double way = clock.RealNow / SECONDS_ONE_WAY % 2;
            double share = way < 1 ? way : 2 - way;
            return (float)(LEAST_ALPHA + (1 - LEAST_ALPHA) * share);
        }
    }
}

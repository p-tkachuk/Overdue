using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Writes the title of a bar of figures, and its figures or what stands in their place.</summary>
    internal sealed class FigureBarWriter
    {
        // For what the player does not know yet.
        private const string UNKNOWN = "???";
        private const float ALPHA_OF_UNKNOWN = 0.4f;

        // How far the title ends before the bar and the figures begin behind its left side, and how far above its top
        // both stand.
        private const int BEFORE = 6;
        private const int FIGURES_FROM = 96;
        private const int ABOVE = 1;

        private const string RISEN = PanelLook.FOLDER + "fs_stat_up.tga";
        private const string FALLEN = PanelLook.FOLDER + "fs_stat_down.tga";
        private const float CHANGE_OF_ARROW = 15f;
        private const int MOST_ARROWS = 5;
        private const int BETWEEN_ARROWS = 11;
        private const int ARROWS_BELOW = 1;

        // A figure in the bar stands on what is filled when that is so much of the bar, and beside it else.
        private const string INNER_FONT = "prochars2";
        private const int INNER_BELOW = 2;
        private const float ENOUGH_FILLED = 0.65f;
        private const string NOTHING = "--";
        private static readonly Vector4 NEARLY_BLACK = new Vector4(0.01f, 0.01f, 0.01f, 1f);

        private readonly IPainter painter;

        public FigureBarWriter(IPainter painter)
        {
            this.painter = painter;
        }

        /// <param name="x">The left side of the bar.</param>
        /// <param name="y">Its top.</param>
        public void WriteTitle(List<Cutout> to, int x, int y, FigureBar bar)
        {
            if (bar.Title == null || !(painter.Font(bar.TitleFont) is IFont font))
            {
                return;
            }

            string title = bar.IsUnknown ? UNKNOWN : bar.Title;
            Vector4 color = bar.IsUnknown ? PanelLook.Faded(bar.TitleColor, ALPHA_OF_UNKNOWN) : bar.TitleColor;
            int width = font.Width(title);
            int left = bar.IsTitleAbove ? x + BarBands.WIDTH / 2 - width / 2 : x - BEFORE - width;
            font.Line(to, title, left, bar.IsTitleAbove ? y - ABOVE - font.Height : y - ABOVE, color);
        }

        public void WriteFigures(List<Cutout> to, int x, int y, FigureBar bar, in BarReading reading)
        {
            if (bar.Figures == BarFigures.None)
            {
                return;
            }

            if (bar.Figures == BarFigures.Inside)
            {
                WriteInside(to, x, y, reading);
            }
            else if (bar.IsUnknown)
            {
                WriteBeside(to, x, y, UNKNOWN, PanelLook.Faded(PanelLook.TEXT_COLOR, ALPHA_OF_UNKNOWN));
            }
            else if (bar.HasArrows && reading.Value != bar.Before)
            {
                PaintArrows(to, x, y, reading.Value - bar.Before);
            }
            else
            {
                WriteBeside(to, x, y, WordOf(bar, reading) ?? FiguresOf(bar, reading), PanelLook.TEXT_COLOR);
            }
        }

        // Null for none.
        private static string WordOf(FigureBar bar, in BarReading reading) =>
            bar.Colors == BarColors.ByValue && bar.Grades != null && reading.HasRoom
                ? bar.Grades[reading.Grade] : bar.Word;

        private static string FiguresOf(FigureBar bar, in BarReading reading) => bar.Figures == BarFigures.Missing
            ? Whole(bar.Most - reading.Value) : string.Concat(Whole(reading.Value), "/", Whole(bar.Most));

        private static string Whole(float number) => ((int)number).ToString(CultureInfo.InvariantCulture);

        private void WriteBeside(List<Cutout> to, int x, int y, string text, in Vector4 color) =>
            painter.Font(PanelLook.THIN_FONT)?.Line(to, text, x + FIGURES_FROM, y - ABOVE, color);

        /// <param name="change">Below 0 when the value has fallen.</param>
        private void PaintArrows(List<Cutout> to, int x, int y, float change)
        {
            string arrow = change > 0f ? RISEN : FALLEN;
            int count = (int)Math.Clamp(Math.Abs(change) / CHANGE_OF_ARROW, 1f, MOST_ARROWS);
            for (int at = 0; at < count; at++)
            {
                var from = new Vector2(x + FIGURES_FROM + at * BETWEEN_ARROWS, y + ARROWS_BELOW);
                painter.Picture(to, arrow, from, null, Vector4.One);
            }
        }

        private void WriteInside(List<Cutout> to, int x, int y, in BarReading reading)
        {
            if (!(painter.Font(INNER_FONT) is IFont font))
            {
                return;
            }

            string text = reading.HasRoom && reading.Value > 0f ? Whole(reading.Value) : NOTHING;
            int width = font.Width(text);
            int filled = reading.LengthOf(reading.Value);
            if (reading.HasRoom && reading.Share >= ENOUGH_FILLED)
            {
                font.Line(to, text, x + filled / 2 - width / 2, y + INNER_BELOW, NEARLY_BLACK);
            }
            else
            {
                font.Line(
                    to, text, x + (filled + BarBands.WIDTH - width) / 2, y + INNER_BELOW, reading.Shade.Middle);
            }
        }
    }
}

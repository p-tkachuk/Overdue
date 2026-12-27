using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints bars of figures, for panels and for sliders.</summary>
    internal sealed class FigureBarPainter
    {
        private const string NOISE = "textures/joey/proc_whitenoise.atd";
        private const float ALPHA_OF_NOISE = 0.2f;

        // The lines that run through what is filled lie at every second row, darker towards the rim.
        private const int LINES = 5;
        private const int MIDDLE_OF_LINES = 3;
        private const int BETWEEN_LINES = 2;
        private static readonly Vector4 OUTER_LINE = ControlColors.Of(0, 32, 0);
        private static readonly Vector4 INNER_LINE = ControlColors.Of(0, 48, 0);
        private static readonly Vector4 MIDDLE_LINE = ControlColors.Of(0, 96, 0);

        private readonly IPainter painter;
        private readonly FigureBarWriter writer;

        public FigureBarPainter(IPainter painter)
        {
            this.painter = painter;
            writer = new FigureBarWriter(painter);
        }

        /// <param name="x">The left side of the bar itself.</param>
        /// <param name="y">Its top.</param>
        public void Paint(List<Cutout> to, int x, int y, FigureBar bar)
        {
            var from = new Vector2(x, y);
            var size = new Vector2(BarBands.WIDTH, BarBands.HEIGHT);
            var reading = new BarReading(bar);
            if (bar.HasFrame)
            {
                painter.Frame(to, PanelLook.FrameOf(bar.IsLit), from, size);
                BarBands.Paint(to, x, x + BarBands.WIDTH, y, BarShades.EMPTY);
            }

            if (reading.HasRoom && bar.IsUnknown)
            {
                painter.Picture(to, NOISE, from, size, PanelLook.Faded(Vector4.One, ALPHA_OF_NOISE));
            }
            else if (reading.HasRoom)
            {
                if (bar.IsFilled)
                {
                    Fill(to, x, y, bar, reading);
                }

                PaintMark(to, x, y, bar, reading);
            }

            writer.WriteTitle(to, x, y, bar);
            writer.WriteFigures(to, x, y, bar, reading);
        }

        private static void Fill(List<Cutout> to, int x, int y, FigureBar bar, in BarReading reading)
        {
            int before = reading.LengthOf(bar.Before);
            if (bar.IsFromBefore)
            {
                int end = Math.Min(BarBands.WIDTH, before + reading.LengthOf(reading.Value - bar.Before));
                FillPart(to, x + before, x + end, y, reading.Shade, bar.HasLines);
                return;
            }

            // What was lost has no size when nothing was.
            int length = reading.LengthOf(reading.Value);
            FillPart(to, x, x + length, y, reading.Shade, bar.HasLines);
            FillPart(to, x + length, x + before, y, BarShades.LOST, bar.HasLines);
        }

        private static void FillPart(List<Cutout> to, int left, int right, int y, in BarShade shade, bool hasLines)
        {
            BarBands.Paint(to, left, right, y, shade);
            for (int line = 1; hasLines && line <= LINES; line++)
            {
                int top = y + line * BETWEEN_LINES;
                ColorFill.Add(to, left, top, right, top + 1, ColorOfLine(line));
            }
        }

        // Counted from 1.
        private static Vector4 ColorOfLine(int line) => line switch
        {
            1 => OUTER_LINE,
            MIDDLE_OF_LINES => MIDDLE_LINE,
            LINES => OUTER_LINE,
            _ => INNER_LINE,
        };

        private static void PaintMark(List<Cutout> to, int x, int y, FigureBar bar, in BarReading reading)
        {
            int length = reading.LengthOf(bar.Mark);
            if (length > 0)
            {
                int left = x + Math.Min(length, BarBands.WIDTH - 1);
                bool isWithin = bar.IsFilled && (bar.Mark <= bar.Before || bar.Mark <= reading.Value);
                BarBands.Paint(to, left, left + 1, y, isWithin ? BarShades.DARK_MARK : BarShades.BRIGHT_MARK);
            }
        }
    }
}

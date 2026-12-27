using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints fields to type in.</summary>
    internal sealed class FieldPainter
    {
        // The mark is a line before a letter when letters go between others, and else one under the letter.
        private const int UPRIGHT_WIDTH = 2;
        private const int LYING_WIDTH = 8;
        private const int LYING_HEIGHT = 2;

        private static readonly Vector4 MARK = ControlColors.Of(0, 240, 255, 255);

        private readonly IPainter painter;

        public FieldPainter(IPainter painter)
        {
            this.painter = painter;
        }

        public void Paint(List<Cutout> to, EditField field, bool hasKeys)
        {
            if (!(painter.Font(field.Font) is IFont font))
            {
                return;
            }

            var text = new FieldText(field, font);
            int top = field.Y + (field.Height - font.Height) / 2;
            if (hasKeys)
            {
                PaintMark(to, field.IsInserting, field.X + FieldText.BEFORE + text.WidthToMark, top, font.Height);
            }

            font.Cut(to, text.Shown, field.X + FieldText.BEFORE, top, text.Room, ControlColors.PLAIN);
        }

        private static void PaintMark(List<Cutout> to, bool isUpright, int left, int top, int height)
        {
            int end = top + height;
            if (isUpright)
            {
                ColorFill.Add(to, left, top, left + UPRIGHT_WIDTH, end, MARK);
            }
            else
            {
                ColorFill.Add(to, left, end - LYING_HEIGHT, left + LYING_WIDTH, end, MARK);
            }
        }
    }
}

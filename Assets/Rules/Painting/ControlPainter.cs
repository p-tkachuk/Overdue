using System.Collections.Generic;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints a control of any kind.</summary>
    internal sealed class ControlPainter
    {
        private readonly ButtonPainter buttons;
        private readonly BarPainter bars;
        private readonly BoxPainter boxes;
        private readonly ListPainter lists;
        private readonly FieldPainter fields;
        private readonly FigureBarPainter figureBars;

        public ControlPainter(IPainter painter)
        {
            var scrollBars = new ScrollBarPainter(painter);
            buttons = new ButtonPainter(painter);
            bars = new BarPainter(painter);
            boxes = new BoxPainter(painter, scrollBars);
            lists = new ListPainter(painter, scrollBars);
            fields = new FieldPainter(painter);
            figureBars = new FigureBarPainter(painter);
        }

        /// <param name="barLook">What a scroll bar looks like; null for the usual look.</param>
        public void Paint(List<Cutout> to, Control control, in ControlUse use, BarLook barLook)
        {
            switch (control)
            {
                case PushButton button:
                    buttons.Paint(to, button, use);
                    break;
                case ProgressBar bar:
                    bars.Paint(to, bar);
                    break;
                case TextBox box:
                    boxes.Paint(to, box, use, barLook);
                    break;
                case RowList list:
                    lists.Paint(to, list, use, barLook);
                    break;
                case EditField field:
                    fields.Paint(to, field, use.HasKeys);
                    break;
                case NumberSlider slider:
                    slider.Bar.IsLit = use.HasKeys;
                    figureBars.Paint(to, slider.BarLeft(), slider.BarTop(), slider.Bar);
                    break;
            }
        }
    }
}

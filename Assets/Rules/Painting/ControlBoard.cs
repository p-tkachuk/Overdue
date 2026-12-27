using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Painting
{
    /// <summary>Paints controls, and has the player work them.</summary>
    public sealed class ControlBoard : IControlBoard
    {
        private readonly IPainter painter;
        private readonly Clock clock;
        private readonly ControlPainter controlPainter;

        // In the order in which they were added.
        private readonly List<Control> controls = new List<Control>();
        private readonly PressedButton pressed = new PressedButton();
        private readonly KeyHolder keys = new KeyHolder();
        private readonly PointerWork pointerWork;
        private readonly KeyWork keyWork;

        public ControlBoard(IPainter painter, Pointer pointer, Clock clock)
        {
            this.painter = painter;
            this.clock = clock;
            controlPainter = new ControlPainter(painter);
            pointerWork = new PointerWork(painter, pointer, controls, keys, pressed);
            keyWork = new KeyWork(painter, controls, keys, pressed);
        }

        public Control PointedAt => pointerWork.PointedAt;

        public BarLook Bars { get; set; }

        public Control WithKeys
        {
            get => keys.Current;
            set => keys.Give(value != null && controls.Contains(value) ? value : null);
        }

        public void Add(Control control)
        {
            if (!controls.Contains(control))
            {
                controls.Add(control);
            }
        }

        public void Remove(Control control)
        {
            if (controls.Remove(control))
            {
                pressed.Forget(control);
                keys.Forget(control);
                pointerWork.Forget(control);
            }
        }

        public void Clear()
        {
            while (controls.Count > 0)
            {
                Remove(controls[controls.Count - 1]);
            }
        }

        public void Write(TextBox box, string text) => LineBreaker.Break(text, painter.Font(box.Font), box);

        public void Frame(bool isPointers)
        {
            pressed.Advance(clock.RealSeconds);
            keys.TakeFromHidden();
            pointerWork.Frame(isPointers);
        }

        public bool Press(string key) => keyWork.Press(key);

        public bool Type(char letter) => keyWork.Type(letter);

        public void Paint(List<Cutout> to)
        {
            // The first lies over the others.
            Control withKeys = keys.Current;
            for (int index = controls.Count - 1; index >= 0; index--)
            {
                Control control = controls[index];
                if (!control.IsUnseen && !control.IsHidden)
                {
                    var use = new ControlUse(
                        control == withKeys, pressed.Is(control), pointerWork.PixelOn(control),
                        pointerWork.HeldOf(control));
                    controlPainter.Paint(to, control, use, Bars);
                }
            }
        }
    }
}

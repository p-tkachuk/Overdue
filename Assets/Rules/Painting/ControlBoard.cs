using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Settings;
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
        private readonly WayWork wayWork;

        /// <param name="movePointer">Puts the pointer on a place of the screen of 640 by 480.</param>
        /// <param name="choices">The player's: what the wheel does with a list.</param>
        public ControlBoard(
            IPainter painter, Pointer pointer, Clock clock, Action<Vector2> movePointer, Choices choices)
        {
            this.painter = painter;
            this.clock = clock;
            controlPainter = new ControlPainter(painter);
            var sliders = new SliderWork(controls);
            pointerWork = new PointerWork(painter, pointer, controls, keys, pressed, sliders);
            keyWork = new KeyWork(painter, controls, keys, pressed, sliders, choices);
            wayWork = new WayWork(controls, keys, keyWork, movePointer);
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

        public bool Press(string key, HeldKeys held = HeldKeys.None) => keyWork.Press(key, held);

        public bool Offer(string key, HeldKeys held) => keyWork.Offer(key, held);

        public bool Walk(string key, HeldKeys held) => wayWork.Walk(key, held);

        public void GoTo(Control control) => wayWork.GoTo(control);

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

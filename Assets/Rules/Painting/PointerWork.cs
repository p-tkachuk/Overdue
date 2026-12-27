using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>What the player does with the mouse on the controls of a board: he points, clicks, lets go and drags.</summary>
    internal sealed class PointerWork
    {
        private const int LEFT_BUTTON = 1;

        private readonly IPainter painter;
        private readonly Pointer pointer;
        private readonly List<Control> controls;
        private readonly KeyHolder keys;
        private readonly PressedButton pressed;
        private readonly SliderWork sliders;

        // The pixel that the pointer was on in the last frame, and whether the button was down.
        private Vector2 pixel;
        private bool wasDown;

        // How far down the pointer was when it last lay on the rows of a pick list, whichever; no number before.
        private float heightOnPickList = float.NaN;

        // The scroll bar on which the button went down, until it goes up; null for none.
        private HeldBar held;

        /// <param name="controls">Those of the board, in the order in which they were added.</param>
        public PointerWork(
            IPainter painter, Pointer pointer, List<Control> controls, KeyHolder keys, PressedButton pressed,
            SliderWork sliders)
        {
            this.painter = painter;
            this.pointer = pointer;
            this.controls = controls;
            this.keys = keys;
            this.pressed = pressed;
            this.sliders = sliders;
        }

        /// <summary>The control that he pointed at in the last frame; null for none.</summary>
        public Control PointedAt { get; private set; }

        /// <summary>Where the pointer is on a control; null when he does not point at it.</summary>
        public Vector2? PixelOn(Control control) => control == PointedAt ? pixel : (Vector2?)null;

        /// <summary>The scroll bar of a control while the button is held on it; null when it is not.</summary>
        public HeldBar HeldOf(Control control) => held?.Control == control ? held : null;

        /// <summary>A control has gone from the board.</summary>
        public void Forget(Control control)
        {
            PointedAt = PointedAt == control ? null : PointedAt;
            held = HeldOf(control) == null ? held : null;
            sliders.Forget(control);
            if (control is ListBox list)
            {
                list.PointedAt = ScrolledRows.NONE;
            }
        }

        /// <summary>One frame. What is asked in it can change everything.</summary>
        /// <param name="isPointers">Whether the pointer is for the controls.</param>
        public void Frame(bool isPointers)
        {
            pixel = new Vector2(MathF.Floor(pointer.Place.X), MathF.Floor(pointer.Place.Y));
            bool isDown = (pointer.Buttons & LEFT_BUTTON) != 0;
            bool hasChanged = isDown != wasDown;
            wasDown = isDown;

            // It can change what the pointer is on.
            sliders.Follow(isPointers, isDown, pixel);
            Control target = isPointers ? FindUnderPointer() : null;
            PointedAt = target;
            FollowHeld(isPointers && isDown);
            FindPointedRows();
            if (!isPointers)
            {
                return;
            }

            if (target is PickList list)
            {
                PointAt(list);
            }

            // Pointing can have taken it away.
            if (hasChanged && (target == null || controls.Contains(target)))
            {
                ChangeButton(target, isDown);
            }
        }

        private Control FindUnderPointer()
        {
            foreach (Control control in controls)
            {
                if (!control.IsDim && !control.IsHidden && control.Encloses(HeightOf(control), pixel))
                {
                    return control;
                }
            }

            return null;
        }

        private int HeightOf(Control control) =>
            ScrolledRows.TryOf(control, painter, out ScrolledRows rows) ? rows.Height : control.Height;

        private void FollowHeld(bool isStillHeld)
        {
            if (!isStillHeld || held == null || held.Control.IsHidden)
            {
                held = null;
            }
            else if (ScrolledRows.TryOf(held.Control, painter, out ScrolledRows rows))
            {
                held.Follow(rows, pixel);
            }
        }

        // Every list box is told, so that those that the pointer has left know it.
        private void FindPointedRows()
        {
            foreach (Control control in controls)
            {
                if (control is ListBox list)
                {
                    list.PointedAt = list == PointedAt ? RowUnderPointer(list) : ScrolledRows.NONE;
                }
            }
        }

        private int RowUnderPointer(RowList list) =>
            ScrolledRows.TryOf(list, painter, out ScrolledRows rows) ? rows.RowAt(pixel) : ScrolledRows.NONE;

        // The pointer chooses only when it goes up or down, so that keys can choose while it lies still.
        private void PointAt(PickList list)
        {
            if (!ScrolledRows.TryOf(list, painter, out ScrolledRows rows) || !rows.IsBeforeBar(pixel)
                || pixel.Y == heightOnPickList)
            {
                return;
            }

            heightOnPickList = pixel.Y;
            keys.Give(list);
            if (controls.Contains(list))
            {
                // The rows can be others now.
                ListWorker.PointAt(list, RowUnderPointer(list));
            }
        }

        /// <param name="target">What the pointer is on; null for nothing.</param>
        private void ChangeButton(Control target, bool isDown)
        {
            if (!isDown)
            {
                (target as PushButton)?.Released?.Invoke();
                return;
            }

            keys.Give(target);
            if (target != null && controls.Contains(target))
            {
                Click(target);
            }
        }

        private void Click(Control control)
        {
            if (control is PushButton button)
            {
                pressed.Press(button);
            }
            else if (control is EditField field)
            {
                new FieldEditor(field, painter.Font(field.Font)).Click((int)pixel.X);
            }
            else if (control is NumberSlider slider)
            {
                sliders.Click(slider, pixel);
            }
            else if (ScrolledRows.TryOf(control, painter, out ScrolledRows rows))
            {
                if (!rows.IsBeforeBar(pixel))
                {
                    held = new HeldBar(rows, pixel);
                }
                else if (control is RowList list)
                {
                    ListWorker.Click(list, rows.RowAt(pixel));
                }
            }
        }
    }
}

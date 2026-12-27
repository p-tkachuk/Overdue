using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>Has the keys and the pointer go from control to control, along their ways or to any of them.</summary>
    internal sealed class WayWork
    {
        // How far right of and below the upper left corner of a control the pointer is put.
        private const float INSIDE = 5f;

        private readonly List<Control> controls;
        private readonly KeyHolder keys;
        private readonly KeyWork keyWork;
        private readonly Action<Vector2> movePointer;

        /// <param name="controls">Those of the board.</param>
        /// <param name="movePointer">Puts the pointer on a place of the screen.</param>
        public WayWork(List<Control> controls, KeyHolder keys, KeyWork keyWork, Action<Vector2> movePointer)
        {
            this.controls = controls;
            this.keys = keys;
            this.keyWork = keyWork;
            this.movePointer = movePointer;
        }

        /// <summary>Goes along the ways of the control that has the keys. That can change everything.</summary>
        /// <returns>Whether there was a control to go to.</returns>
        public bool Walk(string key, HeldKeys held)
        {
            Control target = Find(keys.Current, key, held);
            if (target == null)
            {
                return false;
            }

            GoTo(target);

            // An arrow works there at once, but does not set a number that nobody has seen yet.
            if (key != "TAB" && !(target is NumberSlider) && keys.Current == target)
            {
                keyWork.Press(key, held);
            }

            return true;
        }

        /// <summary>Gives a control the keys and the pointer. Nothing happens for one that cannot have them.</summary>
        public void GoTo(Control control)
        {
            if (!CanHaveKeys(control))
            {
                return;
            }

            // A field that loses them can take them back.
            keys.Give(control);
            if (keys.Current == control)
            {
                movePointer(new Vector2(control.X + INSIDE, control.Y + INSIDE));
            }
        }

        private static Control NextOf(Control control, string key, HeldKeys held)
        {
            Ways ways = control.Ways;
            return key switch
            {
                "TAB" => (held & HeldKeys.Shift) != 0 ? ways?.Before : ways?.Next,
                "LEFTARROW" => ways?.Left,
                "RIGHTARROW" => ways?.Right,
                "UPARROW" => ways?.Up,
                "DOWNARROW" => ways?.Down,
                _ => null,
            };
        }

        // The first one on the way that the player can use; null when the way ends or goes round before.
        private Control Find(Control from, string key, HeldKeys held)
        {
            var passed = new HashSet<Control>();
            Control at = from;
            while (at != null && passed.Add(at))
            {
                at = NextOf(at, key, held);
                if (at != null && !passed.Contains(at) && !at.IsDim && CanHaveKeys(at))
                {
                    return at;
                }
            }

            return null;
        }

        private bool CanHaveKeys(Control control) =>
            control != null && controls.Contains(control) && KeyHolder.CanHave(control);
    }
}

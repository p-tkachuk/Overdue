using System;
using System.Collections.Generic;
using Overdue.Play;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using MapVector2 = System.Numerics.Vector2;

namespace Overdue.App
{
    /// <summary>
    /// The keyboard and the mouse, told in the game's terms: keys by its names, and the pointer on its screen of 640 by
    /// 480. A key counts by where it is on an American keyboard, whatever is written on it.
    /// </summary>
    public sealed class Controls : IDisposable
    {
        private const float WIDTH = 640f;
        private const float HEIGHT = 480f;

        private const string WHEEL_UP = "MWHEELUP";
        private const string WHEEL_DOWN = "MWHEELDOWN";

        private static readonly string[] MOUSE_BUTTONS = { "MOUSE1", "MOUSE2", "MOUSE3" };

        private readonly List<KeyChange> changes = new List<KeyChange>();
        private readonly RepeatedKeys repeated = new RepeatedKeys();
        private readonly TypedLetters typed = new TypedLetters();

        // Which keys were down in the frame before, and after them which buttons of the mouse.
        private readonly bool[] held = new bool[KeyPlaces.ALL.Length + MOUSE_BUTTONS.Length];

        // Where the pointer is on the game's screen. One that is put away stays where it was, or is brought.
        private MapVector2 pointer = new MapVector2(WIDTH / 2f, HEIGHT / 2f);

        // Where in the window the mouse was as the game moved it, until it is anywhere else; null when it is not moved.
        private Vector2? movedFrom;

        private bool isAway;

        // Whether the window filled the screen in the frame before.
        private bool wasFull = Screen.fullScreen;

        /// <summary>
        /// How the system holds a pointer that is not put away. It stays on the screen that the window fills, and does
        /// not go over to a second one. In a window, without the focus and in the Editor it goes where it likes.
        /// </summary>
        public static CursorLockMode FreePointer =>
            Screen.fullScreen && Application.isFocused && !Application.isEditor
                ? CursorLockMode.Confined
                : CursorLockMode.None;

        /// <summary>
        /// Puts the pointer away, so that the mouse only turns something, or brings it back where it was, or where
        /// <see cref="MovePointer"/> has brought it meanwhile.
        /// </summary>
        /// <param name="isSeen">
        /// Whether the system shows one that is not put away. The game paints its own, and there are not to be two.
        /// </param>
        public void PutPointerAway(bool isWanted, bool isSeen)
        {
            CursorLockMode wanted = isWanted ? CursorLockMode.Locked : FreePointer;
            bool shows = isSeen && !isWanted;
            if (Cursor.lockState != wanted || Cursor.visible != shows)
            {
                Cursor.visible = shows;
                Cursor.lockState = wanted;
            }

            // The system keeps a pointer that is put away in the middle of the window.
            bool isBack = isAway && !isWanted;
            isAway = isWanted;
            if (isBack)
            {
                MovePointer(pointer);
            }
        }

        /// <summary>
        /// Brings the pointer to a place on the game's screen. One that is put away is there when it is seen again.
        /// </summary>
        public void MovePointer(MapVector2 place)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            pointer = place;
            if (isAway)
            {
                return;
            }

            // The mouse says where it is now only some time later.
            movedFrom = mouse.position.ReadValue();
            mouse.WarpCursorPosition(ToWindow(place, Screen.width, Screen.height));
        }

        /// <summary>From now on somebody else shows the pointer or not, and it is not moved here.</summary>
        public void LeavePointer() => isAway = false;

        /// <summary>What happened since the frame before. The list is filled anew by the next call.</summary>
        public FrameInput Read(float seconds)
        {
            changes.Clear();
            KeepPointer();
            ReadKeys(Keyboard.current);
            repeated.Add(changes, seconds);
            string letters = typed.Take(Keyboard.current, changes);
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return new FrameInput(seconds, changes, pointer, letters: letters);
            }

            ReadButtons(mouse);
            Vector2 place = mouse.position.ReadValue();
            if (!isAway && place != movedFrom)
            {
                movedFrom = null;
                pointer = ToScreen(place, Screen.width, Screen.height);
            }

            Vector2 step = mouse.delta.ReadValue();
            return new FrameInput(
                seconds, changes, pointer, new MapVector2(step.x, -step.y), ButtonsOf(mouse), letters);
        }

        public void Dispose() => typed.Dispose();

        /// <summary>A place in the window, from its lower left, on the game's screen, whose middle is the window's.</summary>
        public static MapVector2 ToScreen(Vector2 place, float width, float height)
        {
            float scale = HEIGHT / height;
            return new MapVector2(((place.x - (width / 2f)) * scale) + (WIDTH / 2f), (height - place.y) * scale);
        }

        /// <summary>The other way round.</summary>
        public static Vector2 ToWindow(MapVector2 place, float width, float height)
        {
            float scale = height / HEIGHT;
            return new Vector2(((place.X - (WIDTH / 2f)) * scale) + (width / 2f), height - (place.Y * scale));
        }

        private static int ButtonsOf(Mouse mouse) =>
            (mouse.leftButton.isPressed ? 1 : 0) + (mouse.rightButton.isPressed ? 2 : 0)
            + (mouse.middleButton.isPressed ? 4 : 0);

        // When the window begins or ceases to fill the screen, the mouse is at another place of the game's screen, and
        // nobody has moved it. The pointer stays on what it was on, as that may be the button that has done it.
        private void KeepPointer()
        {
            if (Screen.fullScreen != wasFull)
            {
                wasFull = Screen.fullScreen;
                MovePointer(pointer);
            }
        }

        private void ReadKeys(Keyboard keyboard)
        {
            for (int index = 0; index < KeyPlaces.ALL.Length; index++)
            {
                (string name, Key[] places) = KeyPlaces.ALL[index];
                bool isHeld = false;
                bool wasPressed = false;
                foreach (Key place in places)
                {
                    isHeld |= keyboard != null && keyboard[place].isPressed;
                    wasPressed |= keyboard != null && keyboard[place].wasPressedThisFrame;
                }

                Note(index, name, isHeld, wasPressed);
            }
        }

        private void ReadButtons(Mouse mouse)
        {
            for (int button = 0; button < MOUSE_BUTTONS.Length; button++)
            {
                ButtonControl control = button == 0 ? mouse.leftButton
                    : button == 1 ? mouse.rightButton : mouse.middleButton;
                Note(
                    KeyPlaces.ALL.Length + button, MOUSE_BUTTONS[button], control.isPressed,
                    control.wasPressedThisFrame);
            }

            // The wheel is a key that goes down and up at once.
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f)
            {
                string name = wheel > 0f ? WHEEL_UP : WHEEL_DOWN;
                changes.Add(new KeyChange(name, true));
                changes.Add(new KeyChange(name, false));
            }
        }

        private void Note(int index, string name, bool isHeld, bool wasPressed)
        {
            // One that went down and up between two frames is told as both.
            if (!held[index] && (isHeld || wasPressed))
            {
                changes.Add(new KeyChange(name, true));
                held[index] = true;
            }

            if (held[index] && !isHeld)
            {
                changes.Add(new KeyChange(name, false));
                held[index] = false;
            }
        }
    }
}

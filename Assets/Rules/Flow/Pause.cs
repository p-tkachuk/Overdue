using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>
    /// The pause of the whole game. That of the console's command leaves the keys alone. That of the key asks whether
    /// the program is to end, and has all keys until it is over.
    /// </summary>
    public sealed class Pause : IPause
    {
        private const string COMMAND = "pause";
        private const string KEY = "F10";
        private const string ENTER = "ENTER";
        private const string OTHER_ENTER = "KP_ENTER";
        private const string PICTURE = "graphics/menu/pause.tga";
        private const string QUESTION = "graphics/menu/pressenter.tga";
        private const float LEFT = 256f;
        private const float PICTURE_TOP = 224f;
        private const float QUESTION_TOP = 256f;

        private readonly IPainter painter;
        private readonly Func<bool> hasMenu;
        private readonly Action quit;
        private Kind kind;

        /// <param name="console">Gets the command.</param>
        /// <param name="hasMenu">Says whether a menu is open now.</param>
        /// <param name="quit">Ends the program, some moments after it is asked.</param>
        public Pause(IPainter painter, ICommands console, Func<bool> hasMenu, Action quit)
        {
            this.painter = painter;
            this.hasMenu = hasMenu;
            this.quit = quit;
            console.Add(COMMAND, _ => Turn(Kind.Silent));
        }

        private enum Kind
        {
            None,

            /// <summary>It only says that there is a pause.</summary>
            Silent,

            /// <summary>It asks whether the program is to end.</summary>
            Asking,
        }

        public bool IsOn => kind != Kind.None;

        public bool Press(string key, HeldKeys held)
        {
            if (key == KEY)
            {
                PressOwn(held);
                return true;
            }

            if (kind != Kind.Asking)
            {
                return false;
            }

            if (key == ENTER || key == OTHER_ENTER)
            {
                quit();
            }
            else if (!hasMenu())
            {
                End();
            }

            return true;
        }

        public void End() => kind = Kind.None;

        public void Paint(List<Cutout> to)
        {
            if (!IsOn || hasMenu())
            {
                return;
            }

            painter.Picture(to, PICTURE, new Vector2(LEFT, PICTURE_TOP), null, Vector4.One);
            if (kind == Kind.Asking)
            {
                painter.Picture(to, QUESTION, new Vector2(LEFT, QUESTION_TOP), null, Vector4.One);
            }
        }

        private void PressOwn(HeldKeys held)
        {
            if ((held & HeldKeys.Shift) != 0)
            {
                quit();
            }
            else if (!hasMenu())
            {
                Turn(Kind.Asking);
            }
        }

        // Ends the pause that there is, of whatever kind, or begins one.
        private void Turn(Kind begun) => kind = IsOn ? Kind.None : begun;
    }
}

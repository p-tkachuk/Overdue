using System;
using System.Collections.Generic;
using Overdue.Holding;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>
    /// Passes the keys of each frame on to who takes them: the pause, an open screen, a control of the dialogs, or what
    /// they are bound to.
    /// </summary>
    internal sealed class KeyDesk
    {
        private const string SHIFT = "SHIFT", CONTROL = "CTRL";

        private readonly IKeys keys;
        private readonly Holds holds;
        private readonly Func<string, bool> takes;
        private readonly Func<IScreen> screen;
        private readonly PauseTurn pause;

        // What went up while a level was loading.
        private readonly List<string> late = new List<string>();

        private readonly HashSet<string> down = new HashSet<string>();

        private HeldKeys held;

        /// <param name="takes">
        /// Gets each key that goes down while the game has the keys, and says whether it is for nobody else.
        /// </param>
        /// <param name="screen">Says which screen is open; null for none.</param>
        /// <param name="pause">Gets each key that goes down before anybody else.</param>
        public KeyDesk(IKeys keys, Holds holds, Func<string, bool> takes, Func<IScreen> screen, PauseTurn pause)
        {
            this.keys = keys;
            this.holds = holds;
            this.takes = takes;
            this.screen = screen;
            this.pause = pause;
        }

        /// <summary>Whether the player holds a key down, whoever gets it.</summary>
        public bool IsDown(string key) => down.Contains(key);

        /// <summary>
        /// Who gets a key is looked up for each of them, as the one before can change it. A tool reads the keys itself
        /// while it has them. One that goes up is told all the same, as it may hold something.
        /// </summary>
        public void Pass(in FrameInput input)
        {
            foreach (string key in late)
            {
                keys.Release(key);
            }

            late.Clear();
            for (int index = 0; index < input.Keys.Count; index++)
            {
                KeyChange change = input.Keys[index];
                Hold(change);
                if (!change.IsDown)
                {
                    keys.Release(change.Key);
                }
                else
                {
                    Press(change.Key);
                }
            }

            foreach (char letter in input.Letters)
            {
                if (HasScreen(out IScreen open))
                {
                    open.Type(letter);
                }
            }
        }

        /// <summary>The same while a level is loading: nothing is pressed, and what goes up is told afterwards.</summary>
        public void Keep(IReadOnlyList<KeyChange> changes)
        {
            for (int index = 0; index < changes.Count; index++)
            {
                Hold(changes[index]);
                if (!changes[index].IsDown)
                {
                    late.Add(changes[index].Key);
                }
            }
        }

        private void Press(string key)
        {
            if (pause.Press(key, held))
            {
                return;
            }

            if (HasScreen(out IScreen open))
            {
                open.Press(key, held);
            }
            else if (holds.Of(Things.Keys) < Holder.Menu && !takes(key))
            {
                keys.Press(key);
            }
        }

        private bool HasScreen(out IScreen open)
        {
            open = holds.Of(Things.Keys) == Holder.Menu ? screen() : null;
            return open != null;
        }

        private void Hold(in KeyChange change)
        {
            if (change.IsDown)
            {
                down.Add(change.Key);
            }
            else
            {
                down.Remove(change.Key);
            }

            HeldKeys one = change.Key switch
            {
                SHIFT => HeldKeys.Shift,
                CONTROL => HeldKeys.Control,
                _ => HeldKeys.None,
            };
            held = change.IsDown ? held | one : held & ~one;
        }
    }
}

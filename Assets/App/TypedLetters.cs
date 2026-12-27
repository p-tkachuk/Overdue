using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Overdue.Play;
using UnityEngine.InputSystem;

namespace Overdue.App
{
    /// <summary>The letters that the player types, as his own keyboard has them. One that is held counts once.</summary>
    internal sealed class TypedLetters : IDisposable
    {
        private readonly StringBuilder letters = new StringBuilder();

        // The one that is listened to; null for none.
        private Keyboard keyboard;

        /// <summary>The letters since it was asked last.</summary>
        /// <param name="now">The keyboard that there is; null for none.</param>
        /// <param name="changes">What happened to the keys since then.</param>
        public string Take(Keyboard now, IReadOnlyList<KeyChange> changes)
        {
            Listen(now);

            // Windows types a held key again and again. Then none goes down.
            string taken = changes.Any(change => change.IsDown) ? letters.ToString() : string.Empty;
            letters.Clear();
            return taken;
        }

        public void Dispose() => Listen(null);

        private void Listen(Keyboard now)
        {
            if (keyboard == now)
            {
                return;
            }

            if (keyboard != null)
            {
                keyboard.onTextInput -= Add;
            }

            keyboard = now;
            if (keyboard != null)
            {
                keyboard.onTextInput += Add;
            }
        }

        private void Add(char letter)
        {
            if (!char.IsControl(letter))
            {
                letters.Append(letter);
            }
        }
    }
}

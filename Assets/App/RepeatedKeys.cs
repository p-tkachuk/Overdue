using System;
using System.Collections.Generic;
using Overdue.Play;

namespace Overdue.App
{
    /// <summary>
    /// The few keys that go down again and again while they are held. All others go down once, however long they are
    /// held.
    /// </summary>
    internal sealed class RepeatedKeys
    {
        // As Windows has it when nobody has chosen otherwise.
        private const float FIRST_SECONDS = 0.5f;
        private const float NEXT_SECONDS = 1f / 30f;

        private static readonly HashSet<string> NAMES = new HashSet<string>
        {
            "BACKSPACE", "PGUP", "PGDN", "KP_PGUP", "KP_PGDN",
        };

        // The one of them that went down last; null for none.
        private string held;
        private float left;

        /// <summary>Adds to what happened in a frame that the key went down again.</summary>
        public void Add(List<KeyChange> changes, float seconds)
        {
            left -= seconds;
            foreach (KeyChange change in changes)
            {
                if (change.IsDown)
                {
                    // Any other key ends it, too.
                    held = NAMES.Contains(change.Key) ? change.Key : null;
                    left = FIRST_SECONDS;
                }
                else if (change.Key == held)
                {
                    held = null;
                }
            }

            // Once in a frame at most, also in a long one.
            if (held != null && left <= 0f)
            {
                changes.Add(new KeyChange(held, true));

                // What the frame was too long counts for the next time, but no more than one time is made up for.
                left = Math.Max(left + NEXT_SECONDS, 0f);
            }
        }
    }
}

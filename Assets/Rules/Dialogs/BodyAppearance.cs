using System;
using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>
    /// How the bodies of windows come letter by letter. One that is all there stays so, also when it gets longer.
    /// </summary>
    internal sealed class BodyAppearance
    {
        private const int LETTERS_IN_SECOND = 80;
        private const int MILLISECONDS = 1000;

        // The windows whose body is all there, by when they opened.
        private readonly Dictionary<int, long> complete = new Dictionary<int, long>();

        /// <summary>Begins anew with all windows.</summary>
        public void Forget() => complete.Clear();

        /// <summary>Has the body of a window all there from now on.</summary>
        public void Complete(WindowPage page) => complete[page.Window] = page.Opened;

        /// <summary>Whether the body of a window is all there. From then on it is.</summary>
        /// <param name="now">In milliseconds, as <see cref="WindowPage.Opened"/> is.</param>
        public bool IsComplete(WindowPage page, long now)
        {
            if (complete.TryGetValue(page.Window, out long opened) && opened == page.Opened)
            {
                return true;
            }

            bool isComplete = (page.Traits & WindowTraits.Whole) != 0 || page.Body.Length == 0
                || now - page.Opened > (long)page.Body.Length * MILLISECONDS / LETTERS_IN_SECOND;
            if (isComplete)
            {
                Complete(page);
            }

            return isComplete;
        }

        /// <summary>How many letters are there while the body appears.</summary>
        public static int LettersAt(WindowPage page, long now) =>
            (int)Math.Clamp((now - page.Opened) * LETTERS_IN_SECOND / MILLISECONDS, 0, page.Body.Length);
    }
}

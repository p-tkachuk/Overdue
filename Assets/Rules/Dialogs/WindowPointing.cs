using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Dialogs
{
    /// <summary>Remembers which window the player points at, and which of its choices.</summary>
    internal sealed class WindowPointing
    {
        /// <summary>Null for none.</summary>
        public SeenWindow Window { get; private set; }

        /// <summary>The number of the choice; null when he points beside them.</summary>
        public int? Choice { get; private set; }

        public bool IsAt(WindowPage page) => Window != null && Window.Is(page);

        /// <summary>He points at none.</summary>
        public void Forget() => (Window, Choice) = (null, null);

        /// <summary>Finds out where he points now.</summary>
        /// <param name="windows">By their places.</param>
        public void Find(List<SeenWindow> windows, Vector2 pointer)
        {
            SeenWindow before = windows.Find(one => IsAt(one.Page) && one.IsUnder(pointer));
            Window = before;
            if (before?.Layout.ChoiceAt(pointer) == null)
            {
                // Who comes from elsewhere gets to the choice of the last window, which lies over the others.
                SeenWindow last = before == null ? windows.FindLast(one => one.IsUnder(pointer)) : null;
                Window = last?.Layout.ChoiceAt(pointer) != null ? last : windows.Find(one => one.IsUnder(pointer));
            }

            Choice = Window?.Layout.ChoiceAt(pointer);
        }
    }
}

using System.Numerics;

namespace Overdue.Dialogs
{
    /// <summary>A window as it was painted last.</summary>
    internal sealed class SeenWindow
    {
        public SeenWindow(WindowPage page, WindowLayout layout, bool isComplete)
        {
            Page = page;
            Layout = layout;
            IsComplete = isComplete;
        }

        public WindowPage Page { get; }

        public WindowLayout Layout { get; }

        /// <summary>Whether its body was all there.</summary>
        public bool IsComplete { get; }

        /// <summary>Whether the player can point at it, wherever he does.</summary>
        public bool CanBePointedAt => (Page.Traits & (WindowTraits.Aside | WindowTraits.Backdrop)) == 0;

        /// <summary>Whether the player points at it, if nothing lies over it.</summary>
        public bool IsUnder(Vector2 pointer) => CanBePointedAt && Layout.Encloses(pointer);

        /// <summary>Whether it is the same window, which has not opened anew since.</summary>
        public bool Is(WindowPage page) => Page.Window == page.Window && Page.Opened == page.Opened;
    }
}

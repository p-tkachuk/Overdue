using Overdue.Tools.Interface;
using UnityEngine;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>One page of the debug menu. It keeps nothing of the story but what is chosen on it.</summary>
    internal abstract class DebugPage
    {
        /// <summary>The room that a page has, in canvas units.</summary>
        public const float WIDTH = 1644f;
        public const float HEIGHT = 816f;

        /// <summary>From the edge of a panel to what is in it.</summary>
        public const float PAD = 14f;

        protected DebugPage(DebugDesk desk, DebugKit kit, RectTransform root)
        {
            Desk = desk;
            Kit = kit;
            Root = root;
        }

        public RectTransform Root { get; }

        protected DebugDesk Desk { get; }

        protected DebugKit Kit { get; }

        protected PlayedStory Play => Desk.Play;

        /// <summary>The menu has opened, perhaps on another story than the last time.</summary>
        public abstract void Begin();

        /// <summary>Shows the story as it is now.</summary>
        public abstract void Refresh();

        /// <summary>Once a frame while the page shows.</summary>
        public abstract void Tick();

        /// <summary>For Escape: closes what lies over the page.</summary>
        /// <returns>False when nothing does.</returns>
        public abstract bool GoBack();
    }
}

using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Menus
{
    /// <summary>
    /// A screen that takes everything from the player as long as it is open: the menus, and the screen of a shop. The
    /// part Menus keeps the first, the part Screens the second; asked by Play, one for each and for the program. Each
    /// opens by itself: the menus by lines of the console, a shop when a dialog has opened one. While it is open it has
    /// the keys and the pointer in <c>Holds</c>, as <c>Holder.Menu</c>; the menus have the time as well, a shop the
    /// leader.
    /// </summary>
    public interface IScreen
    {
        /// <summary>
        /// A story begins, a new one or one of a save, before the first entry of its dialogs runs. What was open is
        /// closed, and nobody is told.
        /// </summary>
        void Begin(Story story);

        bool IsOpen { get; }

        /// <summary>A key goes down. Asked while it is open and no tool has the keys. It is for nobody else.</summary>
        void Press(string key, HeldKeys held);

        /// <summary>The player types a letter; <see cref="Press"/> has had its key before.</summary>
        void Type(char letter);

        /// <summary>
        /// One frame, behind the keys: the pointer does its work, and what moves goes on by the time that really
        /// passes. Asked in every frame, also while it is closed.
        /// </summary>
        void Frame();

        /// <summary>Adds all that it shows. Asked while it is open; windows are not painted then.</summary>
        void Paint(List<Cutout> to);
    }
}

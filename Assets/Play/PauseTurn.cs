using System;
using System.Collections.Generic;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Play
{
    /// <summary>
    /// The pause in a frame: which keys go to it, whether the game stands still for it, and what is seen.
    /// </summary>
    internal sealed class PauseTurn
    {
        private static readonly string[] BUTTONS = { "MOUSE1", "MOUSE2", "MOUSE3" };

        private readonly IPause pause;
        private readonly Holds holds;
        private readonly Func<bool> hasMenu;

        // The buttons of the mouse, added up, that have gone down in a pause. Nobody else is told of them until they go
        // down anew, so that a click that ends the pause does nothing in the game.
        private int spent;

        /// <param name="hasMenu">Whether a menu is open. It goes on in a pause.</param>
        public PauseTurn(IPause pause, Holds holds, Func<bool> hasMenu)
        {
            this.pause = pause;
            this.holds = holds;
            this.hasMenu = hasMenu;
        }

        /// <summary>Whether all but the keys and the console stands still.</summary>
        public bool IsStill => pause.IsOn && !hasMenu();

        /// <summary>A key goes down, and nobody else has got it yet.</summary>
        /// <returns>Whether it is for nobody else.</returns>
        public bool Press(string key, HeldKeys held)
        {
            if (IsStill && Array.IndexOf(BUTTONS, key) is int button && button >= 0)
            {
                spent |= 1 << button;
            }

            return holds.Of(Things.Keys) != Holder.Tool && pause.Press(key, held);
        }

        /// <summary>Which buttons of the mouse are down for the game, of those that are down.</summary>
        public int Left(int buttons)
        {
            spent &= buttons;
            return buttons & ~spent;
        }

        /// <summary>The level is left, or another story comes.</summary>
        public void End() => pause.End();

        /// <summary>Adds the pause, over all else.</summary>
        public void Paint(List<Cutout> to) => pause.Paint(to);
    }
}

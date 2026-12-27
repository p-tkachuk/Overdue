using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>
    /// The pause of the whole game, which the player makes and ends with a key. Kept by the part Flow, one for the
    /// program. Asked by Play, which has everything stand still for it, sounds too.
    /// </summary>
    public interface IPause
    {
        /// <summary>Whether there is a pause now. An open menu goes on all the same.</summary>
        bool IsOn { get; }

        /// <summary>
        /// A key goes down. Asked before anybody else gets it, also while a menu is open; not while a level is on its
        /// way, nor while a tool has the keys.
        /// </summary>
        /// <param name="key">The game's name of the key, in capitals.</param>
        /// <returns>Whether it was for the pause, and so is for nobody else.</returns>
        bool Press(string key, HeldKeys held);

        /// <summary>Another level or story comes: there is no pause any more.</summary>
        void End();

        /// <summary>
        /// Adds what is seen of it. Asked last in every frame, also when there is no pause. Then nothing is added.
        /// </summary>
        void Paint(List<Cutout> to);
    }
}

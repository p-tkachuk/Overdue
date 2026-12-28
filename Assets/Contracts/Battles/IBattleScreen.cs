using System;
using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// What lies over the level in a battle, and how the player chooses: the plaques of the party, commands, lists and
    /// the line of help. One for the program; asked by Play while a battle is in <see cref="Phase.Arriving"/> or
    /// <see cref="Phase.Fighting"/>. What is chosen, and how, is <see cref="IPlayersChoice"/>.
    /// </summary>
    public interface IBattleScreen
    {
        /// <summary>
        /// Begins with a battle as soon as its opening has ended, before anybody has gone to his place, and again,
        /// with the same battle, when the party has changed.
        /// </summary>
        void Begin(Battle battle, ICourse course, Party party);

        /// <summary>
        /// A key goes down that no window of a dialog has taken.
        /// </summary>
        /// <returns>Whether it was meant for the battle; else it does what it is bound to.</returns>
        bool Press(string key);

        /// <summary>One frame, behind the keys and behind what the battle has done in it.</summary>
        /// <param name="isPointers">
        /// Whether the pointer is for the battle. A window of a dialog, a menu or a tool can have it.
        /// </param>
        void Frame(bool isPointers);

        /// <summary>
        /// Adds what is seen now. Under the windows of the dialogs. Asked in <see cref="Phase.Closing"/> too, where
        /// only the news that were just passing are left, for the rest of their second.
        /// </summary>
        void Paint(List<Cutout> to);
    }

    /// <summary>
    /// The pages after a battle that was won: the experience and what the beaten have left. Black is behind them. They
    /// have the keys until the last one is closed. One for the program.
    /// </summary>
    public interface IBattleResults
    {
        /// <summary>
        /// Opens them. All that they tell is taken here, so the party can get the booty at once, or behind them.
        /// </summary>
        /// <param name="party">Before it gets the booty. Of it only <see cref="Member.ToldLevel"/> is changed.</param>
        /// <param name="then">Is run once, when the player has seen all.</param>
        void Open(Battle battle, Party party, Action then);

        /// <summary>Whether a page is open.</summary>
        bool IsOpen { get; }

        /// <summary>
        /// Shuts them, as the level is left before the player has seen all. "Then" is not run any more. Nothing happens
        /// while none is open.
        /// </summary>
        void Close();

        /// <summary>A key goes down.</summary>
        /// <returns>Whether the key was meant for the pages. While none is open, none is.</returns>
        bool Press(string key);

        /// <summary>Adds the page, which covers all. Nothing while none is open.</summary>
        void Paint(List<Cutout> to);
    }
}

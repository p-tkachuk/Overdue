using System.Collections.Generic;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// What marks fighters and spots in the level: rings, crosses, arrows, the net of ways, and the numbers that rise
    /// from somebody. It shows the record of the battle and what <see cref="IPlayersChoice"/> says, and changes nothing
    /// but <see cref="Battle.Rising"/>. One for the program.
    /// </summary>
    public interface IBattleMarks
    {
        /// <summary>
        /// Whether the net of ways is seen, also while nobody is to step; a line of the console says so. It holds from
        /// battle to battle.
        /// </summary>
        bool IsNetShown { get; set; }

        /// <summary>
        /// One frame: moves <see cref="Battle.Rising"/> on, and adds to <see cref="Shown.Patches"/>. Asked as long as
        /// there is a battle, whatever its phase, behind the frame of <see cref="IBattleScreen"/> and after the view
        /// of this frame has been chosen.
        /// </summary>
        /// <param name="shown">Its eye is the one that the picture is taken from.</param>
        void Show(Battle battle, Shown shown);

        /// <summary>
        /// Adds the numbers as the last <see cref="Show"/> has left them. They lie under all of
        /// <see cref="IBattleScreen"/>, so this is asked before it. Not asked without a battle.
        /// </summary>
        void Paint(List<Cutout> to);
    }
}

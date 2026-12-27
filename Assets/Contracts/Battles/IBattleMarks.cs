using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// What marks fighters and spots in the level: the net of ways, arrows, rings, and the numbers that rise from
    /// somebody. It only shows the record of the battle.
    /// </summary>
    public interface IBattleMarks
    {
        /// <summary>Whether the net of ways is seen; a line of the console says so.</summary>
        bool IsNetShown { get; set; }

        /// <summary>
        /// One frame: moves <see cref="Battle.Rising"/> on, and adds to the patches and the cutouts. After the view of
        /// this frame has been chosen.
        /// </summary>
        void Show(Battle battle, Shown shown);
    }
}

namespace Overdue.Battles
{
    /// <summary>
    /// Reads what is written down for a battle: its layout, and by what rules somebody in it chooses. Kept by the part
    /// Battles; asked by its running battle, and by Play before one is begun. It keeps nothing: each call reads anew.
    /// May be asked from any thread.
    /// </summary>
    public interface IBattleFiles
    {
        /// <summary>
        /// The layout of a map's battle.
        /// </summary>
        /// <param name="mapName">The map, without a folder and an ending. Case does not count.</param>
        /// <returns>Null when there is none, or when its file cannot be read, which is logged.</returns>
        BattleLayout Layout(string mapName, int number);

        /// <summary>The rules by which somebody chooses what to do.</summary>
        /// <param name="path">The file, as a record of the game's data names it.</param>
        /// <returns>Null when there is none, or when it cannot be read, which is logged.</returns>
        Tactics Tactics(string path);
    }
}

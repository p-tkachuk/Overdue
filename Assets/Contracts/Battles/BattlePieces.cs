namespace Overdue.Battles
{
    /// <summary>
    /// The pieces of the part Battles that a running battle asks, each one for the program. Made by Play, which sets
    /// all of them, and read by <see cref="IBattles"/>.
    /// </summary>
    public sealed class BattlePieces
    {
        public IBattleFiles Files { get; set; }

        public IField Field { get; set; }

        public IStage Stage { get; set; }

        public IFighters Fighters { get; set; }

        public IFighterEffects Effects { get; set; }

        public ITurns Turns { get; set; }

        public IDeeds Deeds { get; set; }

        public IBattleSpells Spells { get; set; }

        public IBattleView View { get; set; }

        public IBattleCommands Commands { get; set; }

        /// <summary>The one that the screen goes by. Only <see cref="IPlayersChoice.Asked"/> is read of it.</summary>
        public IPlayersChoice Choice { get; set; }

        public IBattleScreen Screen { get; set; }

        public IBattleResults Results { get; set; }
    }
}

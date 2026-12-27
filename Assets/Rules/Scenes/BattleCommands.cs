namespace Overdue.Scenes
{
    /// <summary>
    /// The commands by which a script tells the battle that goes on what it is time for. An actor gets somebody of a
    /// battle by <see cref="CastingCommands"/>.
    /// </summary>
    internal sealed class BattleCommands
    {
        private readonly Casting casting;

        public BattleCommands(Casting casting)
        {
            this.casting = casting;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForBattle("displaydamage", (fight, run, command) => fight.ShowDamage());
            book.AddForBattle("radius_attack", (fight, run, command) =>
            {
                if (casting.GripOf(run.Cast, command.Actor) != null)
                {
                    fight.Spread(command.Whole(0));
                }
            });
        }
    }
}

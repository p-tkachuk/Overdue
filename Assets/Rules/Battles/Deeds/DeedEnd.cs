namespace Overdue.Battles
{
    /// <summary>Ends deeds that were shown on somebody by a script.</summary>
    internal sealed class DeedEnd
    {
        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly DeedNumbers numbers;

        public DeedEnd(Battle battle, RunningDeeds deeds, DeedNumbers numbers)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.numbers = numbers;
        }

        /// <summary>
        /// The script of a deed has ended. Its numbers rise now if the script has not said when, and last of all who
        /// waits for its end goes on.
        /// </summary>
        public void Close(RunningDeed deed)
        {
            if (!deed.HasShownNumbers)
            {
                numbers.Show();
            }

            deeds.Release(deed);
            battle.TellBars();
            deeds.End(deed);
        }
    }
}

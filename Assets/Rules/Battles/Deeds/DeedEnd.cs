namespace Overdue.Battles
{
    /// <summary>Ends deeds: what they have done is shown, and who waits for them goes on.</summary>
    internal sealed class DeedEnd
    {
        private readonly Battle battle;
        private readonly RunningDeeds deeds;

        public DeedEnd(Battle battle, RunningDeeds deeds)
        {
            this.battle = battle;
            this.deeds = deeds;
        }

        /// <summary>Nothing is shown on anybody because of it any more, and the bars show how everybody is.</summary>
        public void Show(RunningDeed deed)
        {
            deeds.Release(deed);
            battle.TellBars();
        }

        /// <summary>The same, and then it is over.</summary>
        public void Close(RunningDeed deed)
        {
            Show(deed);
            deeds.End(deed);
        }
    }
}

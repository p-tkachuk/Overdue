namespace Overdue.Battles
{
    /// <summary>Shows how somebody comes into the battle, and how he falls in it.</summary>
    internal sealed class EntranceDeeds
    {
        private const string DEATH = "deathscript", USUAL_DEATH = "_death";

        // No script shows the death of a boss, unless his record says that it is like any other.
        private const string BOSS = "boss", DIES_AS_USUAL = "normaldeath";

        private readonly RunningDeeds deeds;
        private readonly DeedScripts scripts;

        public EntranceDeeds(RunningDeeds deeds, DeedScripts scripts)
        {
            this.deeds = deeds;
            this.scripts = scripts;
        }

        public void Bring(RunningDeed deed, Fighter who, string script)
        {
            deed.Newcomer = who;
            scripts.Play(deed, script, hasView: true, (null, null), () => deeds.End(deed));
        }

        public void Fall(RunningDeed deed, Fighter who)
        {
            if (who.Record.Number(BOSS) != 0f && who.Record.Number(DIES_AS_USUAL) == 0f)
            {
                deeds.End(deed);
                return;
            }

            string script = who.Record.Text(DEATH);
            if (script.Length == 0)
            {
                script = DeedClass.Script(who, DeedClass.Of(who) + USUAL_DEATH);
            }

            scripts.Play(deed, script, hasView: false, (who.Body, who.Body), () => deeds.End(deed));
        }
    }
}

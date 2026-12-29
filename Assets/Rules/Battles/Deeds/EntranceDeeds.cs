using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;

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
        private readonly WaitingBodies waiting;
        private readonly Choices choices;

        /// <param name="waiting">Gives a body to who comes without one.</param>
        public EntranceDeeds(RunningDeeds deeds, DeedScripts scripts, WaitingBodies waiting, Choices choices)
        {
            this.deeds = deeds;
            this.scripts = scripts;
            this.waiting = waiting;
            this.choices = choices;
        }

        public void Bring(RunningDeed deed, Fighter who, string script) =>
            scripts.Play(deed, script, hasView: true, (null, null), () =>
            {
                // Not before the end: until then the script can still make the one whom he is to have.
                who.Body ??= TakeWaiting();
                deeds.End(deed);
            });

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

        // The light that the script has given him was meant for the picture of his coming.
        private Entity TakeWaiting()
        {
            Entity body = waiting.Take();
            if (choices.MendsBattles && body != null)
            {
                Lighting his = body.Look.Lighting;
                body.Look.Lighting = new Lighting(Lighting.BY_MAP, his.Color, his.Lamp);
            }

            return body;
        }
    }
}

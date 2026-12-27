using System.Linq;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Finds the script that shows a blow.</summary>
    internal sealed class BlowScript
    {
        private const string PLAIN_BEAT = "_atak0_", PLAIN_SHOT = "_atak1_", NO_WEAPON = "none";
        private const string BEAT = "beatscript", SHOT = "rangescript", USES_VIEW = "usecamera";
        private const string MISSED = "_miss";

        private readonly IThings things;
        private readonly IGameRecords records;

        public BlowScript(IThings things, IGameRecords records)
        {
            this.things = things;
            this.records = records;
        }

        /// <summary>Whether a blow is shown with the view, and not beside the game.</summary>
        public static bool HasView(BlowPlan plan) =>
            DeedClass.IsCharacter(plan.By) || (plan.Record != null && plan.Record.Number(USES_VIEW) != 0f);

        /// <param name="hasMissed">Whether somebody was struck at, and was not hit.</param>
        public string NameOf(BlowPlan plan, bool hasMissed)
        {
            string name = plan.Record == null
                ? DeedClass.Of(plan.By) + (plan.IsBeat ? PLAIN_BEAT : PLAIN_SHOT) + WeaponOf(plan.By)
                : plan.Record.Text(plan.IsBeat ? BEAT : SHOT);
            return DeedClass.Script(plan.By, hasMissed ? name + MISSED : name);
        }

        private string WeaponOf(Fighter who)
        {
            GameRecord weapon = DeedClass.IsCharacter(who)
                ? who.Member.Worn.Select(one => records.Find(one.Name))
                    .FirstOrDefault(one => one != null && things.SlotOf(one) == Slot.Weapon)
                : null;
            return weapon?.Name ?? NO_WEAPON;
        }
    }
}

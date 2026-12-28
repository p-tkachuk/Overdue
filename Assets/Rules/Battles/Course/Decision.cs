using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>Says when a battle is decided, and when it already looks so while the last ones still fall.</summary>
    internal sealed class Decision
    {
        // Marks of a record: who wins the battle by falling, whether he falls like all others, and who need not fall.
        private const string BOSS = "boss", USUAL_DEATH = "normaldeath", NO_TARGET = "notarget";

        private readonly CourseState state;

        // Those whose fall was shown to its end. One who was brought back to life can still be here.
        private readonly HashSet<Fighter> beaten = new HashSet<Fighter>();

        public Decision(CourseState state)
        {
            this.state = state;
        }

        private IEnumerable<Fighter> Party => state.Battle.Fighters.Where(one => one.Side == Side.Party);

        /// <summary>Whether he counts among those who still have to fall. None of the party does.</summary>
        public static bool IsBoss(Fighter one) => one.Side != Side.Party && one.Record.Number(BOSS) != 0f;

        /// <summary>Whether a boss counts as fallen only when his fall has been shown.</summary>
        public static bool DiesAsOthersDo(Fighter boss) => boss.Record.Number(USUAL_DEATH) != 0f;

        /// <summary>Another battle begins.</summary>
        public void Begin() => beaten.Clear();

        /// <summary>Somebody falls, perhaps not for the first time. He is not beaten until that is over.</summary>
        public void BeginFall(Fighter who) => beaten.Remove(who);

        public void EndFall(Fighter who) => beaten.Add(who);

        /// <summary>Whether it is decided, and how.</summary>
        public bool IsMade(out Outcome outcome)
        {
            if (Party.All(IsBeaten))
            {
                outcome = Outcome.Lost;
                return true;
            }

            outcome = Outcome.Won;
            int bosses = state.Battle.Bosses;
            return bosses < 0 ? !state.Battle.Fighters.Any(HasToBeBeaten) : bosses == 0;
        }

        /// <summary>
        /// Whether nobody needs to do anything more, though somebody may still fall. It goes by who lives, and so it
        /// can be wrong.
        /// </summary>
        public bool SeemsMade()
        {
            if (IsMade(out _) || !Party.Any(IsAlive))
            {
                return true;
            }

            Battle battle = state.Battle;
            return battle.Bosses < 0
                ? !battle.Fighters.Any(one => one.Side != Side.Party && IsAlive(one))
                : battle.Bosses <= 1 && battle.Fighters.Count(one => IsBoss(one) && one.IsDead && one.HasFallen) == 1;
        }

        private static bool IsAlive(Fighter one) => !one.IsDead;

        // Whose death nobody has to take note of any more, as an item has brought him back, is not beaten.
        private bool IsBeaten(Fighter one) => one.HasFallen && beaten.Contains(one);

        private bool HasToBeBeaten(Fighter one) =>
            one.Side == Side.Enemy && !one.Record.Has(NO_TARGET) && !IsBeaten(one);
    }
}

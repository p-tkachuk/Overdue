using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Reads from a list of effects how far they reach.</summary>
    internal static class ReachReader
    {
        private const string PARTY = "party";
        private const string AROUND_SELF = "radial";
        private const string AROUND_TARGET = "sphere";
        private const string SPARES_PARTY = "safe";
        private const string SPARES_ENEMIES = "safemonsters";

        public static Reach Read(IReadOnlyList<Effect> effects)
        {
            // 0 for those that are not there, which means the same as one that is there with 0.
            float aroundSelf = 0f;
            float aroundTarget = 0f;
            bool sparesParty = false;
            bool sparesEnemies = false;
            foreach (Effect effect in effects)
            {
                switch (effect.Name)
                {
                    case PARTY:
                        return new Reach(ReachKind.Party, 0f, false, false);
                    case AROUND_SELF:
                        aroundSelf = effect.Amount;
                        break;
                    case AROUND_TARGET:
                        aroundTarget = effect.Amount;
                        break;
                    case SPARES_PARTY:
                        sparesParty = true;
                        break;
                    case SPARES_ENEMIES:
                        sparesEnemies = true;
                        break;
                }
            }

            if (aroundSelf != 0f)
            {
                return new Reach(ReachKind.AroundSelf, aroundSelf, sparesParty, sparesEnemies);
            }

            return aroundTarget != 0f
                ? new Reach(ReachKind.AroundTarget, aroundTarget, sparesParty, sparesEnemies)
                : new Reach(ReachKind.One, 0f, false, false);
        }
    }
}

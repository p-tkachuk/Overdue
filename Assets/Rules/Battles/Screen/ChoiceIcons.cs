using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// Which enemy has which icon. An enemy keeps his place, so that a number means the same one all through a battle.
    /// </summary>
    internal sealed class ChoiceIcons
    {
        public const int MOST = 6;

        private readonly List<Fighter> places = new List<Fighter>(MOST);

        // Those who lay there dead when it began. They have a place like all others, and keep it.
        private readonly HashSet<Fighter> lying = new HashSet<Fighter>();

        /// <summary>From the left; null where the enemy is gone and nobody has come yet.</summary>
        public IReadOnlyList<Fighter> Places => places;

        /// <summary>Whoever has a place, from 0; null for nobody.</summary>
        public Fighter At(int place) => place < places.Count ? places[place] : null;

        public void Begin(Battle battle)
        {
            places.Clear();
            lying.Clear();
            lying.UnionWith(battle.Fighters.Where(Lies));
            Follow(battle);
        }

        /// <summary>Takes the places of those who are gone, and gives places to those who have come.</summary>
        public void Follow(Battle battle)
        {
            for (int place = 0; place < places.Count; place++)
            {
                if (places[place] != null && IsGone(battle, places[place]))
                {
                    places[place] = null;
                }
            }

            foreach (Fighter one in battle.Fighters)
            {
                if (one.Side == Side.Enemy && !places.Contains(one) && !one.Record.Has("notarget")
                    && !IsGone(battle, one))
                {
                    Give(one);
                }
            }
        }

        // One who stays lying stops nobody any more when his death is over.
        private static bool Lies(Fighter one) => one.IsDead && one.Body?.Stops == Stops.Nothing;

        private bool IsGone(Battle battle, Fighter one) =>
            !battle.Fighters.Contains(one) || (Lies(one) && !lying.Contains(one));

        private void Give(Fighter one)
        {
            int free = places.IndexOf(null);
            if (free >= 0)
            {
                places[free] = one;
            }
            else if (places.Count < MOST)
            {
                places.Add(one);
            }
        }
    }
}

using System.Collections.Generic;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for who answers the scripts of a battle for all deeds but spells: it lets the numbers rise that wait.
    /// </summary>
    internal sealed class CastFight : ISceneFight
    {
        private readonly List<string> diary;

        public CastFight(List<string> diary) => this.diary = diary;

        public Battle Battle { get; set; }

        /// <summary>What it finds for every number.</summary>
        public Entity Found { get; set; }

        public Entity Find(int number, bool isWhoIsThere)
        {
            diary.Add($"find {number} {isWhoIsThere}");
            return Found;
        }

        public void ShowDamage()
        {
            diary.Add("show damage");
            Battle.TellBars();
            foreach (Rising one in Battle.ToRise)
            {
                Battle.Rising.Add(one);
            }

            Battle.ToRise.Clear();
        }

        public void Spread(float speed) => diary.Add($"spread {speed}");

        public void Mark(Entity made) => diary.Add($"mark {made.Number}");

        public bool CanMove(Entity who) => who != Found;

        public bool CanTurn(Entity who) => who == Found;
    }
}

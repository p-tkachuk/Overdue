using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>
    /// Answers the scripts of a battle while a spell is being shown, as to when its numbers rise. All else is for who
    /// has answered them before.
    /// </summary>
    internal sealed class SpellFight : ISceneFight
    {
        private readonly ISceneFight others;
        private readonly Battle battle;
        private readonly SpellCasts casts;

        /// <param name="others">Who answers for all other deeds, and lets the numbers rise.</param>
        public SpellFight(ISceneFight others, Battle battle, SpellCasts casts)
        {
            this.others = others;
            this.battle = battle;
            this.casts = casts;
        }

        public Entity Find(int number, bool isWhoIsThere) => others.Find(number, isWhoIsThere);

        public void ShowDamage()
        {
            casts.NoteStopped();
            SpellCast cast = casts.Last;
            if (cast == null)
            {
                others.ShowDamage();
                return;
            }

            if (cast.IsRingOn)
            {
                cast.IsRingOn = false;
                return;
            }

            bool isAgain = cast.HasShownNumbers;
            cast.HasShownNumbers = true;
            others.ShowDamage();
            if (isAgain)
            {
                RiseAnew(cast);
            }
        }

        public void Spread(float speed)
        {
            casts.NoteStopped();
            SpellCast cast = casts.Last;
            if (cast == null)
            {
                others.Spread(speed);
            }
            else
            {
                cast.IsRingOn = true;
            }
        }

        public void Mark(Entity made) => others.Mark(made);

        public bool CanMove(Entity who) => others.CanMove(who);

        public bool CanTurn(Entity who) => others.CanTurn(who);

        private void RiseAnew(SpellCast cast)
        {
            foreach (Rising number in cast.Numbers)
            {
                battle.Rising.Add(new Rising(number.Over, number.Text, number.Kind));
            }
        }
    }
}

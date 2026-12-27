using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// Aims at somebody or at a spot, with the pointer or a number, says what is to be said, and looks there.
    /// </summary>
    internal sealed class ChoiceAiming
    {
        private readonly ChoiceState state;
        private readonly ChoiceIcons icons;
        private readonly ChoicePlaces places;
        private readonly ChoiceNumbers numbers;
        private readonly ChoiceTaken taken;
        private readonly ChoiceAim aim;
        private readonly ChoiceWords words;
        private readonly IBattleView view;

        // At whom the player has aimed last in this choice, also when nothing could be aimed; null for nobody.
        private Fighter before;

        public ChoiceAiming(
            ChoiceState state, ChoiceIcons icons, ChoicePlaces places, ChoiceNumbers numbers, ChoiceTaken taken,
            ChoiceAim aim, ChoiceWords words, IBattleView view)
        {
            this.state = state;
            this.icons = icons;
            this.places = places;
            this.numbers = numbers;
            this.taken = taken;
            this.aim = aim;
            this.words = words;
            this.view = view;
        }

        /// <summary>A choice begins: nobody was aimed at yet.</summary>
        public void Start()
        {
            aim.Drop();
            before = null;
        }

        /// <summary>Something was taken, and the player goes on to say to whom it is to be done.</summary>
        public void Take(ChoicePlan plan)
        {
            taken.Take(plan);
            state.Plan = plan;
            state.Stage = ChoosingOf.Target;
        }

        /// <summary>At the enemy who has an icon. Nothing changes where nobody has it.</summary>
        public void AimAtIcon(int place)
        {
            Fighter target = icons.At(place);
            if (target == null)
            {
                return;
            }

            aim.Renew();
            before = target;
            if (!target.IsDead && Judge(target) is Aimed aimed)
            {
                aim.AtIcon(place, aimed);
            }

            LookAt(target.Spot);
        }

        /// <summary>
        /// At one of the party, dead or alive. Beyond them, and when it is refused to him in a way that does not count,
        /// it looks at whom it was aimed before, if that is still known.
        /// </summary>
        public void AimAtFace(int place)
        {
            JudgeFace(place);
            LookAt(before?.Spot);
        }

        /// <summary>
        /// At a spot to which he can step. Where there is none any more it looks at the one of the party who has this
        /// place. When something is still taken from a choice that was cut off, that one is judged instead, and an
        /// aimed spot stays.
        /// </summary>
        public void AimAtPlace(int place)
        {
            if (taken.First != null)
            {
                JudgeFace(place);
                LookAt(aim.Spot ?? before?.Spot);
                return;
            }

            aim.Renew();
            aim.Spot = places.For(state.Asked).ElementAtOrDefault(place);
            if (aim.Spot != null)
            {
                words.Say("ClickToMove", state.Asked.Member.Name);
            }

            LookAt(aim.Spot ?? state.InParty(place)?.Spot);
        }

        /// <summary>As the player has given the command to step by its number.</summary>
        public void AimAtFirstPlace()
        {
            numbers.IsForEnemies = false;
            IReadOnlyList<Spot> free = places.For(state.Asked);
            Spot first = state.Battle.Spots.FirstOrDefault(free.Contains);
            aim.Spot = first;
            LookAt(first);
        }

        /// <summary>
        /// As the player has given the command to strike by its number: at the first enemy whom he can reach, else at
        /// the first who lives. Nothing is said.
        /// </summary>
        public void AimStrikeAtFirst()
        {
            numbers.IsForEnemies = true;
            int[] living = Enumerable.Range(0, icons.Places.Count)
                .Where(place => icons.At(place)?.IsDead == false)
                .ToArray();
            if (living.Length == 0)
            {
                return;
            }

            int first = living.Where(place => JudgeStrike(place) == Aimed.Open).DefaultIfEmpty(living[0]).First();
            aim.AtIcon(first, JudgeStrike(first));
            LookAt(icons.At(first).Spot);
        }

        /// <summary>
        /// As the player has taken a row by its number: at the first on the side of the keys for whom it is, else at
        /// the first on the other side.
        /// </summary>
        public void AimAtFirst(ChoicePlanOfList plan)
        {
            if (!AimAtFirst(plan, numbers.IsForEnemies) && !AimAtFirst(plan, !numbers.IsForEnemies)
                && plan is ChoiceThing thing)
            {
                numbers.IsForEnemies = false;
                aim.IsKind = thing.IsKind;
                Say(thing.JudgeNobody(state.Asked));
            }
        }

        private bool AimAtFirst(ChoicePlanOfList plan, bool isAtEnemies)
        {
            IReadOnlyList<Fighter> side = isAtEnemies ? icons.Places : state.Party;
            for (int place = 0; place < side.Count; place++)
            {
                Fighter target = side[place];
                if (target != null && plan.CanBeFirst(state.Asked, target))
                {
                    TakeAsFirst(plan, target, place, isAtEnemies);
                    return true;
                }
            }

            return false;
        }

        private void TakeAsFirst(ChoicePlanOfList plan, Fighter target, int place, bool isEnemy)
        {
            ChoiceVerdict verdict = plan.JudgeFirst(state.Asked, target);
            if (isEnemy)
            {
                aim.AtIcon(place, verdict.Aimed);
            }
            else
            {
                aim.AtFace(place, verdict.Aimed);
            }

            numbers.IsForEnemies = isEnemy;
            numbers.Last = place + 1;
            aim.IsKind = plan.IsKindToFirst(target);
            before = plan.CountsFirst(target) ? target : null;
            Say(verdict);
        }

        private void JudgeFace(int place)
        {
            aim.Renew();
            if (state.InParty(place) is Fighter target)
            {
                before = target;
                if (Judge(target) is Aimed aimed)
                {
                    aim.AtFace(place, aimed);
                }
            }
        }

        // Says what comes of it, whatever the command is. Null when there is nothing by which to judge, or nobody for
        // whom.
        private Aimed? Judge(Fighter target)
        {
            ChoicePlan plan = taken.First;
            if (plan == null || state.Asked == null)
            {
                return null;
            }

            ChoiceVerdict verdict = plan.Judge(state.Asked, target);
            aim.IsKind = plan.IsKindTo(target);
            aim.WholeSide = plan.HasArea ? target.Side : (Side?)null;
            if (verdict.Aimed == Aimed.Refused && plan.ForgetsRefused(target))
            {
                before = null;
            }

            Say(verdict);
            return verdict.Aimed;
        }

        private Aimed JudgeStrike(int place) => state.Plan.Judge(state.Asked, icons.At(place)).Aimed;

        private void Say(ChoiceVerdict? verdict)
        {
            if (verdict is ChoiceVerdict said)
            {
                words.Say(said.Words, said.Values);
            }
        }

        private void LookAt(Spot spot)
        {
            if (spot != null)
            {
                view.LookAt(spot);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for blows and effects: each strike goes as a test has said, and what is put on somebody is only noted.
    /// </summary>
    internal sealed class BlowsOnCall : IBlows, IFighterEffects
    {
        private readonly List<string> diary;

        public BlowsOnCall(List<string> diary) => this.diary = diary;

        /// <summary>How the next strikes go. Without one a strike lands with a damage of 5.</summary>
        public Queue<BlowResult> Results { get; } = new Queue<BlowResult>();

        /// <summary>What <see cref="IBlows.Damage"/> gives next; 10 without one.</summary>
        public Queue<float> Draws { get; } = new Queue<float>();

        /// <summary>The effects that do not count as done when they are put on somebody.</summary>
        public HashSet<string> InVain { get; } = new HashSet<string>();

        /// <summary>How a list of effects reads: "hp=5 burn=0.5".</summary>
        public static string Read(IEnumerable<Effect> effects) =>
            string.Join(" ", effects.Select(one => $"{one.Name}={one.Amount.ToString(CultureInfo.InvariantCulture)}"));

        public BlowResult Strike(Story story, Fighter by, Fighter at, Blow blow)
        {
            bool isPlain = blow.ChanceFactor == 1f && blow.DamageFactor == 1f;
            string factors = isPlain ? string.Empty : FormattableString.Invariant(
                $" chance x{blow.ChanceFactor} harm x{blow.DamageFactor}");
            diary.Add($"strike {at.Member.Name} with [{Read(blow.Effects)}]{factors}");
            return Results.Count > 0 ? Results.Dequeue() : new BlowResult(true, 5);
        }

        public float Damage(Story story, Fighter by, Fighter at, Blow blow)
        {
            diary.Add($"draw for {at.Member.Name}");
            return Draws.Count > 0 ? Draws.Dequeue() : 10f;
        }

        public void Hurt(Fighter who, float damage)
        {
            diary.Add($"hurt {who.Member.Name} {damage.ToString(CultureInfo.InvariantCulture)}");
            who.Member.Health = Math.Max(0f, who.Member.Health - damage);
        }

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts)
        {
            diary.Add($"put on {on.Member.Name} {Read(effects)}{(lasts ? " for good" : string.Empty)}");
            if (on.IsDead && effects.Any(one => one.Name == "resurrect"))
            {
                on.Member.Health = 1f;
            }

            foreach (Effect effect in effects.Where(one => one.Name == "add_hp" && !on.IsDead))
            {
                on.Member.Health += effect.Amount;
            }

            return effects.Where(one => !InVain.Contains(one.Name)).ToArray();
        }

        public void GoAgain(Fighter fighter) => diary.Add($"again {fighter.Member.Name}");

        public float Chance(Story story, Fighter by, Fighter at, Blow blow) => throw new NotSupportedException();

        public float FactorOf(Story story, Fighter by) => throw new NotSupportedException();

        public void TakeOff(Fighter from, string effect) => throw new NotSupportedException();

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => diary.Add($"ready {fighter.Member.Name}");
    }
}

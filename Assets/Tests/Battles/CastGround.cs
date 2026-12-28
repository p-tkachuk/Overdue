using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Stands in for the ground of a battle, for its view and for its course.</summary>
    internal sealed class CastGround : IField, IBattleView, ICourse
    {
        private readonly List<string> diary;

        public CastGround(List<string> diary) => this.diary = diary;

        /// <summary>Whom a spell reaches that reaches several.</summary>
        public List<Fighter> Around { get; } = new List<Fighter>();

        /// <summary>What the entry of a spot does; null for nothing.</summary>
        public Action Telling { get; set; }

        public Reach ReachOf(IReadOnlyList<Effect> effects)
        {
            float around = effects.FirstOrDefault(one => one.Name == "sphere").Amount;
            return around > 0f
                ? new Reach(ReachKind.AroundTarget, around, false, false)
                : new Reach(ReachKind.One, 0f, false, false);
        }

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false)
        {
            diary.Add($"reach {reach.Distance} around {around.Block.Number}{(isTurned ? " turned" : string.Empty)}");
            return Around.ToArray();
        }

        public void LookAt(Spot spot, bool isHit = false) =>
            diary.Add($"look at {spot.Block.Number}{(isHit ? " hit" : string.Empty)}");

        public void Tell(Block block, string key)
        {
            diary.Add($"tell {block.Number} {key}");
            Telling?.Invoke();
        }

        public void Lay(Battle battle) => throw new NotSupportedException();

        public bool CanStrike(Spot from, Spot to) => throw new NotSupportedException();

        public bool CanShoot(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null) =>
            throw new NotSupportedException();

        public void Begin(Battle battle, in Eye from) => throw new NotSupportedException();

        public void LookFrom(Spot spot) => throw new NotSupportedException();

        public void LetGo() => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        public void Frame(float seconds) => throw new NotSupportedException();

        public void KeepWithin(float yaw, float width) => throw new NotSupportedException();

        public void Move(Vector3 way) => throw new NotSupportedException();

        void IBattleView.End() => throw new NotSupportedException();

        public bool CanChoose(Fighter who) => throw new NotSupportedException();

        public void ChooseFor(Fighter who) => throw new NotSupportedException();

        public void Choose(Turn turn) => throw new NotSupportedException();

        public void EndOpening() => throw new NotSupportedException();

        public void EndStep() => throw new NotSupportedException();

        public void EndTurn() => throw new NotSupportedException();

        public void End(Outcome outcome) => throw new NotSupportedException();

        public void GiveVictory() => throw new NotSupportedException();

        public Fighter Bring(GameRecord record, string spot, string script, Action then) =>
            throw new NotSupportedException();

        public void Exchange(Spot one, Spot other) => throw new NotSupportedException();

        public void Remove(Fighter who) => throw new NotSupportedException();

        public void Swap(string who, string with) => throw new NotSupportedException();
    }
}

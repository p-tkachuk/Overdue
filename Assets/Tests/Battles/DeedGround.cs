using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the ground of a battle, for who chooses on it, for the view and for the bodies: a test says what
    /// can be reached, and at which spot tactics aim.
    /// </summary>
    internal sealed class DeedGround : IField, ITactician, IBattleView, IStage
    {
        private readonly List<string> diary;
        private Action arrived;

        public DeedGround(List<string> diary) => this.diary = diary;

        /// <summary>Whether one of the party can strike from beside, wherever he stands.</summary>
        public bool IsBeside { get; set; }

        /// <summary>Whether one who is not commanded can shoot, wherever he stands.</summary>
        public bool IsInSight { get; set; }

        /// <summary>The way to everywhere; null for none.</summary>
        public Spot[] Path { get; set; }

        /// <summary>Where tactics aim, and where one hides; null for nobody and nowhere.</summary>
        public Spot Aim { get; set; }

        /// <summary>Whom a blow reaches that reaches several. Only the living are given.</summary>
        public List<Fighter> Around { get; } = new List<Fighter>();

        /// <summary>The one who was sent has come to his spot.</summary>
        public void Arrive() => arrived();

        public bool CanStrike(Spot from, Spot to) => IsBeside;

        public bool CanShoot(Battle battle, Spot from, Spot to) => IsInSight;

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to) => Path;

        public Reach ReachOf(IReadOnlyList<Effect> effects)
        {
            float around = effects.FirstOrDefault(one => one.Name == "sphere").Amount;
            float self = effects.FirstOrDefault(one => one.Name == "radial").Amount;
            return effects.Any(one => one.Name == "party") ? new Reach(ReachKind.Party, 0f, false, false)
                : self > 0f ? new Reach(ReachKind.AroundSelf, self, false, false)
                : around > 0f ? new Reach(ReachKind.AroundTarget, around, false, false)
                : new Reach(ReachKind.One, 0f, false, false);
        }

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false)
        {
            string middle = around == null ? "nothing" : around.Block.Number.ToString();
            diary.Add($"reach {reach.Distance} around {middle}{(isTurned ? " turned" : string.Empty)}");
            return Around.Where(one => !one.IsDead).ToArray();
        }

        public Spot Find(Battle battle, Fighter who, Aim aim)
        {
            diary.Add($"aim {aim.Kind}");
            return Aim;
        }

        public Spot FindCover(Battle battle, Fighter who) => Aim;

        public void LookAt(Spot spot, bool isHit = false) =>
            diary.Add($"look at {spot.Block.Number}{(isHit ? " hit" : string.Empty)}");

        public void Step(Fighter who, Action then)
        {
            diary.Add($"walk {who.Member.Name} to {who.Spot.Block.Number}");
            arrived = then;
        }

        public void Lay(Battle battle) => throw new NotSupportedException();

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null) =>
            throw new NotSupportedException();

        public IReadOnlyList<Move> Choose(Battle battle, Fighter who, Tactics tactics) =>
            throw new NotSupportedException();

        public void Begin(Battle battle, in Eye from) => throw new NotSupportedException();

        public void LookFrom(Spot spot) => throw new NotSupportedException();

        public void LetGo() => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        public void Frame(float seconds) => throw new NotSupportedException();

        public void KeepWithin(float yaw, float width) => throw new NotSupportedException();

        public void Move(Vector3 way) => throw new NotSupportedException();

        void IBattleView.End() => throw new NotSupportedException();

        public void Begin(Battle battle, IWalksRun walks) => throw new NotSupportedException();

        public bool Bring(Fighter who) => throw new NotSupportedException();

        public void Arm(Fighter who) => throw new NotSupportedException();

        public void Arrive(Fighter who, Action then) => throw new NotSupportedException();

        public void GoBack(Fighter who) => throw new NotSupportedException();

        public void Settle(IReadOnlyList<Fighter> them) => throw new NotSupportedException();

        public bool LeaveDead(Fighter who) => throw new NotSupportedException();

        public void Raise(Fighter who) => diary.Add($"raise {who.Member.Name}");

        public void Remove(Fighter who) => throw new NotSupportedException();

        void IStage.Tick() => throw new NotSupportedException();

        void IStage.End() => throw new NotSupportedException();
    }
}

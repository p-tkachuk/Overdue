using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the pieces that have to do with who fights and where, and writes down what is asked of them.
    /// </summary>
    internal sealed class BoutStage : IBattleFiles, IField, IStage, IFighters, IFighterEffects, IBattleView
    {
        private readonly List<string> diary;
        private readonly Dictionary<Fighter, Action> coming = new Dictionary<Fighter, Action>();
        private Battle battle;

        public BoutStage(List<string> diary) => this.diary = diary;

        /// <summary>The layouts, by the names of the battles.</summary>
        public Dictionary<string, BattleLayout> Layouts { get; } = new Dictionary<string, BattleLayout>();

        /// <summary>The names of those for whom there is no body, no fighter, or no way to go.</summary>
        public HashSet<string> Bodiless { get; } = new HashSet<string>();

        public HashSet<string> Unmade { get; } = new HashSet<string>();

        public HashSet<string> Near { get; } = new HashSet<string>();

        /// <summary>The drops of the beaten who are rewarded, one after the other.</summary>
        public Queue<Drop> Drops { get; } = new Queue<Drop>();

        /// <summary>From where the view of the last battle has begun.</summary>
        public Eye From { get; private set; }

        /// <summary>What the view was to look at last, and how long its last frame was.</summary>
        public Spot LookedAt { get; private set; }

        public float Seconds { get; private set; }

        /// <summary>Somebody who was sent off, the first of the name, has come to his spot.</summary>
        public void Arrive(string name)
        {
            Fighter who = coming.Keys.First(one => one.Member.Name == name);
            Action then = coming[who];
            coming.Remove(who);
            then();
        }

        public BattleLayout Layout(string mapName, int number) =>
            Layouts.TryGetValue(mapName + number, out BattleLayout layout) ? layout : null;

        public void Lay(Battle battle)
        {
            diary.Add("lay");
            this.battle = battle;
            foreach (Block block in battle.Layout.Blocks.Where(one => one.Kind == BlockKind.Spot))
            {
                Entity entity = battle.Level.Add(new Dictionary<string, string> { ["classname"] = "spot" });
                battle.Spots.Add(new Spot(block, entity));
            }
        }

        void IStage.Begin(Battle battle, IWalksRun walks) => diary.Add("stage begins");

        public bool Bring(Fighter who)
        {
            diary.Add($"bring {who.Member.Name} {who.Number}");
            if (Bodiless.Contains(who.Member.Name))
            {
                return false;
            }

            string its = "character_" + who.Member.Name;
            who.Body = battle.Level.Entities.FirstOrDefault(one => string.Equals(
                one.Words["classname"], its, StringComparison.OrdinalIgnoreCase))
                ?? battle.Level.Add(new Dictionary<string, string> { ["classname"] = who.Member.Name });
            return true;
        }

        public void Arm(Fighter who) => diary.Add("arm " + who.Member.Name);

        public void Arrive(Fighter who, Action then)
        {
            diary.Add($"send {who.Member.Name} to {who.Spot.Block.Number}");
            if (Near.Contains(who.Member.Name))
            {
                then();
            }
            else
            {
                coming[who] = then;
            }
        }

        public void GoBack(Fighter who) => diary.Add("back " + who.Member.Name);

        public void Remove(Fighter who) => diary.Add("remove " + who.Member.Name);

        void IStage.Tick() => diary.Add("stage ticks");

        void IStage.End() => diary.Add("stage ends");

        public Fighter Of(Member member, int number)
        {
            diary.Add($"member {member.Name} {number}");
            var record = new GameRecord(member.Name, RecordKind.Npc, new Dictionary<string, string>());
            return Unmade.Contains(member.Name) ? null : new Fighter(member, record, Side.Party, number, null);
        }

        public Fighter Of(GameRecord record, LevelWorth worth, int number, Block block)
        {
            diary.Add($"monster {record.Name} {number}{(block == null ? " without a block" : string.Empty)}");
            var member = new Member(record.Name) { Health = 30f };
            return new Fighter(member, record, record.Has("friend") ? Side.Friend : Side.Enemy, number, block);
        }

        public void Release(Fighter fighter)
        {
            diary.Add("release " + fighter.Member.Name);
            fighter.Member.Shields = 0;
            fighter.Member.Health = Math.Max(1f, fighter.Member.Health);
        }

        public void Reward(Story story, Battle battle, Fighter beaten)
        {
            diary.Add("reward " + beaten.Member.Name);
            battle.Booty.Experience += 100;
            battle.Booty.Drops.Add(Drops.Count > 0 ? Drops.Dequeue() : new Drop(0));
        }

        public void Share(Story story, Battle battle, Outcome outcome) => diary.Add(
            $"share {outcome}: {battle.Booty.Money} and {battle.Booty.Things.Count()} things, "
            + (battle.Fighters.Any(one => one.Side == Side.Party && one.IsDead) ? "somebody is dead" : "all live"));

        void IFighterEffects.Begin(Battle battle, Surprise surprise) => diary.Add(
            $"gauges {surprise}: " + string.Join(" ", battle.Fighters.Select(one => one.Member.Name)));

        public void Join(Battle battle, Fighter newcomer) =>
            diary.Add($"gauge {newcomer.Member.Name} {battle.Fighters.Contains(newcomer)}");

        void IBattleView.Begin(Battle battle, in Eye from)
        {
            diary.Add("view begins");
            From = from;
        }

        void IBattleView.Frame(float seconds)
        {
            diary.Add("view goes on");
            Seconds = seconds;
        }

        void IBattleView.End() => diary.Add("view ends");

        public void LetGo() => diary.Add("view lets go");

        public void LookAt(Spot spot, bool isHit = false)
        {
            diary.Add("look at " + spot.Block.Number);
            LookedAt = spot;
        }

        // Nobody asks for the rest.
        public Tactics Tactics(string path) => throw new NotSupportedException();

        public bool CanStrike(Spot from, Spot to) => throw new NotSupportedException();

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null) =>
            throw new NotSupportedException();

        public bool CanShoot(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public Reach ReachOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false) =>
            throw new NotSupportedException();

        public void Step(Fighter who, Action then) => throw new NotSupportedException();

        public void Settle(IReadOnlyList<Fighter> them) => throw new NotSupportedException();

        public bool LeaveDead(Fighter who) => throw new NotSupportedException();

        public void Raise(Fighter who) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts) =>
            throw new NotSupportedException();

        public void TakeOff(Fighter from, string effect) => throw new NotSupportedException();

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();

        public void LookFrom(Spot spot) => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        public void KeepWithin(float yaw, float width) => throw new NotSupportedException();

        public void Move(Vector3 way) => throw new NotSupportedException();
    }
}

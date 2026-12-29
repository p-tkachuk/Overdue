using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>Stands in for all that the course asks beside deeds, spells and dialogs, and writes it down.</summary>
    internal sealed class TurnOthers
        : IFighterEffects, ITactician, IStage, IFighters, IBattleView, IBattleFiles, IGameTexts
    {
        private readonly List<string> diary;

        public TurnOthers(List<string> diary) => this.diary = diary;

        /// <summary>What everybody chooses by his tactics.</summary>
        public IReadOnlyList<Move> Moves { get; set; } = new Move[0];

        /// <summary>The names of those who stay lying there.</summary>
        public HashSet<string> Staying { get; } = new HashSet<string> { "Vex", "Ora" };

        /// <summary>What the next frame gives.</summary>
        public List<EffectTick> Ticks { get; } = new List<EffectTick>();

        /// <summary>The paths of tactics that are not there.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        public IReadOnlyList<string> Differing => throw new NotSupportedException();

        /// <summary>How often the bouge of the party was limited.</summary>
        public int TimesLimited { get; private set; }

        public void LimitBouge(Battle battle) => TimesLimited++;

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks)
        {
            diary.Add("advance " + seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (EffectTick tick in Ticks)
            {
                ticks.Add(tick);
            }

            Ticks.Clear();
        }

        public void MakeReady(Fighter fighter)
        {
            diary.Add("ready " + fighter.Record.Name);
            fighter.Gauge = 1f;
        }

        public IReadOnlyList<Move> Choose(Battle battle, Fighter who, Tactics tactics)
        {
            diary.Add("choose " + who.Record.Name);
            return Moves;
        }

        public Tactics Tactics(string path)
        {
            diary.Add("read " + path);
            return Missing.Contains(path) ? null : new Tactics(new Rule[0]);
        }

        public bool LeaveDead(Fighter who)
        {
            diary.Add("leave " + who.Record.Name);
            return Staying.Contains(who.Record.Name);
        }

        public void GoBack(Fighter who) => diary.Add("back " + who.Record.Name);

        public void Settle(IReadOnlyList<Fighter> them) =>
            diary.Add("settle " + string.Join(" ", them.Select(one => one.Record.Name + one.Spot.Block.Number)));

        public void Remove(Fighter who) => diary.Add("remove " + who.Record.Name);

        public void Reward(Story story, Battle battle, Fighter beaten) => diary.Add("reward " + beaten.Record.Name);

        public void LetGo() => diary.Add("let go");

        public string Text(string name, params object[] values) =>
            values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        // Nobody asks for the rest.
        void IFighterEffects.Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts) =>
            throw new NotSupportedException();

        public void TakeOff(Fighter from, string effect) => throw new NotSupportedException();

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();

        public Spot Find(Battle battle, Fighter who, Aim aim) => throw new NotSupportedException();

        public Spot FindCover(Battle battle, Fighter who) => throw new NotSupportedException();

        void IStage.Begin(Battle battle, IWalksRun walks) => throw new NotSupportedException();

        public bool Bring(Fighter who) => throw new NotSupportedException();

        public void Arm(Fighter who) => throw new NotSupportedException();

        public void Arrive(Fighter who, Action then) => throw new NotSupportedException();

        public void Step(Fighter who, Action then) => throw new NotSupportedException();

        public void Raise(Fighter who) => throw new NotSupportedException();

        void IStage.Tick() => throw new NotSupportedException();

        void IStage.End() => throw new NotSupportedException();

        public Fighter Of(Member member, int number) => throw new NotSupportedException();

        public Fighter Of(GameRecord record, LevelWorth worth, int number, Block block) =>
            throw new NotSupportedException();

        public void Release(Fighter fighter) => throw new NotSupportedException();

        public void Share(Story story, Battle battle, Outcome outcome) => throw new NotSupportedException();

        void IBattleView.Begin(Battle battle, in Eye from) => throw new NotSupportedException();

        public void LookFrom(Spot spot) => throw new NotSupportedException();

        public void LookAt(Spot spot, bool isHit = false) => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        void IBattleView.Frame(float seconds) => throw new NotSupportedException();

        public void KeepWithin(float yaw, float width) => throw new NotSupportedException();

        public void Move(Vector3 way) => throw new NotSupportedException();

        void IBattleView.End() => throw new NotSupportedException();

        public BattleLayout Layout(string mapName, int number) => throw new NotSupportedException();

        public bool HasText(string name) => throw new NotSupportedException();

        public byte[] Table(string name) => throw new NotSupportedException();
    }
}

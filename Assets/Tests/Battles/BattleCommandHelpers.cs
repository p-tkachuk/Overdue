using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The course of the battle, which notes what is asked of it.</summary>
    internal sealed class NotedCourse : ICourse
    {
        private readonly List<string> asked;

        public NotedCourse(List<string> asked) => this.asked = asked;

        /// <summary>Who comes when somebody is brought; null for nobody.</summary>
        public Fighter Newcomer { get; set; }

        /// <summary>What else happens in a call, as an entry of a dialog can run in it.</summary>
        public Action Meanwhile { get; set; }

        public bool CanChoose(Fighter who) => throw new NotSupportedException("That is for the screen.");

        public void ChooseFor(Fighter who) => throw new NotSupportedException("That is for the screen.");

        public void Choose(Turn turn) => throw new NotSupportedException("That is for the screen.");

        public void EndStep() => throw new NotSupportedException("That is for the deeds.");

        public void Tell(Block block, string key) => throw new NotSupportedException("That is for the deeds.");

        public void EndOpening() => Note("end opening");

        public void EndTurn() => Note("end turn");

        public void End(Outcome outcome) => Note("end " + outcome);

        public void GiveVictory() => Note("give victory");

        public Fighter Bring(GameRecord record, string spot, string script, Action then)
        {
            Note($"bring {record.Name} to {spot} by {script ?? "none"}{(then == null ? "" : ", then more")}");
            return Newcomer;
        }

        public void Exchange(Spot one, Spot other) => Note($"exchange {one.Block.Number} {other.Block.Number}");

        public void Remove(Fighter who) => Note("remove " + who.Number);

        public void Swap(string who, string with) => Note($"swap {who} for {with ?? "nobody"}");

        private void Note(string what)
        {
            asked.Add(what);
            Meanwhile?.Invoke();
        }
    }

    /// <summary>Effects that only say what is asked, and what the battle's record says then.</summary>
    internal sealed class NotedEffects : IFighterEffects
    {
        public const float HARM = 5f;

        private readonly BattleCommandStage stage;

        public NotedEffects(BattleCommandStage stage) => this.stage = stage;

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts)
        {
            string all = string.Join(";", effects.Select(one => one.Name + "=" + one.Amount));
            stage.Asked.Add($"put {all} on {on.Number}{(lasts ? " for good" : "")}, {stage.Battle.Rising.Count} rising");
            on.Member.Health -= HARM;
            return effects;
        }

        public void TakeOff(Fighter from, string effect)
        {
            stage.Asked.Add($"take {effect} off {from.Number}");
            from.Member.Health -= HARM;
        }

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();
    }

    /// <summary>Reads a text such as "hp=30;burn=5".</summary>
    internal sealed class EffectReader : IThings
    {
        public IReadOnlyList<Effect> Effects(string text) => text.Split(';').Select(one => one.Split('='))
            .Select(one => new Effect(one[0], float.Parse(one[1], CultureInfo.InvariantCulture))).ToList();

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public Slot? SlotOf(GameRecord thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) => throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();
    }

    internal sealed class NotedView : IBattleView
    {
        private readonly List<string> asked;

        public NotedView(List<string> asked) => this.asked = asked;

        public void LookAt(Spot spot, bool isHit = false) =>
            asked.Add($"look at {spot.Block.Number}{(isHit ? ", hit" : "")}");

        public void KeepWithin(float yaw, float width) => asked.Add(FormattableString.Invariant($"keep {yaw} {width}"));

        public void Move(Vector3 way) => asked.Add(FormattableString.Invariant($"move {way.X} {way.Y} {way.Z}"));

        public void Begin(Battle battle, in Eye from) => throw new NotSupportedException();

        public void LookFrom(Spot spot) => throw new NotSupportedException();

        public void LetGo() => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        public void Frame(float seconds) => throw new NotSupportedException();

        public void End() => throw new NotSupportedException();
    }

    internal sealed class NotedMarks : IBattleMarks
    {
        public bool IsNetShown { get; set; }

        public void Show(Battle battle, Shown shown) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();
    }

    internal sealed class BattleRecords : IGameRecords
    {
        public BattleRecords(params GameRecord[] all) => All = all;

        public IReadOnlyCollection<GameRecord> All { get; }

        public GameRecord Find(string name) =>
            All.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Only a battle can be asked for here.</summary>
    internal sealed class BattleRequests : IRequests
    {
        private readonly List<string> asked;

        public BattleRequests(List<string> asked) => this.asked = asked;

        public void Fight(string battle) => asked.Add($"fight '{battle}'");

        public void RunLine(string line) => throw new NotSupportedException();

        public void RunEntry(string entry) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }
}

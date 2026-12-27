using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Shops;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Has the open shop, and notes when it is left.</summary>
    internal sealed class ShopDoor : IStoryOrders
    {
        public IShopVisit Shop { get; set; }

        /// <summary>What happens as the shop is left, before it is gone.</summary>
        public Action Leaving { get; set; }

        public int Left { get; private set; }

        public void LeaveShop()
        {
            Left++;
            Shop = null;
            Leaving?.Invoke();
        }

        public void Begin(Story story) => throw new NotSupportedException();

        public bool TakeNews() => throw new NotSupportedException();
    }

    /// <summary>Notes the sounds by the last word of their names.</summary>
    internal sealed class ShopSpeaker : IMachine
    {
        private const string BEFORE = "ui/gen/ui_gen_";
        private const string BEHIND = ".wav";

        public List<string> Heard { get; } = new List<string>();

        public void Play(SoundCue cue)
        {
            bool isRight = cue.Name.StartsWith(BEFORE, StringComparison.Ordinal)
                && cue.Name.EndsWith(BEHIND, StringComparison.Ordinal) && cue.Kind == SoundKind.Interface
                && cue.Volume == 1f && !cue.IsLooped && cue.Source == null && cue.Place == null;
            Heard.Add(isRight
                ? cue.Name.Substring(BEFORE.Length, cue.Name.Length - BEFORE.Length - BEHIND.Length)
                : $"wrong {cue.Name} {cue.Kind} {cue.Volume}");
        }

        public void Hush(Entity source) => throw new NotSupportedException();

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();
    }

    /// <summary>Each text is its own name, with the values behind it: "ExitShop(Ropes)".</summary>
    internal sealed class ShopTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>Has a record for every name.</summary>
    internal sealed class ShopRecords : IGameRecords
    {
        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public GameRecord Find(string name) =>
            new GameRecord(name, RecordKind.Object, new Dictionary<string, string>());
    }

    /// <summary>Says how a thing suits somebody, and nothing else.</summary>
    internal sealed class ShopTastes : IThings
    {
        private readonly Dictionary<string, Liking> tastes = new Dictionary<string, Liking>();

        /// <summary>From now on somebody finds a thing so. All others are the same to him.</summary>
        public void Set(string member, string thing, Liking liking) => tastes[$"{member} {thing}"] = liking;

        public Liking Likes(Member member, GameRecord thing) =>
            tastes.TryGetValue($"{member.Name} {thing.Name}", out Liking liking) ? liking : Liking.Same;

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public Slot? SlotOf(GameRecord thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) =>
            throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();
    }
}

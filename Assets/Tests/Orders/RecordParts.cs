using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A table of commands.</summary>
    internal sealed class RecordTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            known[call.Name](call);
            return true;
        }
    }

    /// <summary>
    /// A line whose words are parted by blanks. What is in quotes is one word and means itself. A word that ends in "$"
    /// is the name of a text, and any other that is no number the name of a number, which is 0 before it is set.
    /// </summary>
    internal sealed class RecordCall : ICall
    {
        private readonly List<(string Text, bool IsQuoted)> words = new List<(string, bool)>();
        private readonly Dictionary<string, double> numbers;
        private readonly Dictionary<string, string> texts;

        public RecordCall(string line, Dictionary<string, double> numbers, Dictionary<string, string> texts)
        {
            this.numbers = numbers;
            this.texts = texts;
            string[] parts = line.Split('"');
            for (int index = 0; index < parts.Length; index++)
            {
                words.AddRange(index % 2 == 1
                    ? new[] { (parts[index], true) }
                    : parts[index].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => (word, false)));
            }

            Rest = line.Substring(Name.Length).Trim();
        }

        public string Name => words[0].Text;

        public int Count => words.Count - 1;

        public string Rest { get; }

        public string Text(int index) =>
            index < Count && !words[index + 1].IsQuoted && Word(index).EndsWith('$')
                ? texts.GetValueOrDefault(Word(index), "") : Word(index);

        public double Number(int index) =>
            double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : numbers.GetValueOrDefault(Word(index));

        public string Word(int index) => index < Count ? words[index + 1].Text : "";

        public void Answer(int index, double value)
        {
            if (index < Count)
            {
                numbers[Word(index)] = value;
            }
        }

        public void Answer(int index, string text)
        {
            if (index < Count)
            {
                texts[Word(index)] = text;
            }
        }
    }

    /// <summary>Has a record for all but <see cref="NOTHING"/>, which says nothing.</summary>
    internal sealed class RecordData : IGameRecords
    {
        public const string NOTHING = "nothing";

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public GameRecord Find(string name) =>
            name == null || name == NOTHING
                ? null
                : new GameRecord(name, RecordKind.Object, new Dictionary<string, string>());
    }

    /// <summary>Notes what is asked of the members' rules, and changes nothing.</summary>
    internal sealed class RecordMembers : IMembers
    {
        private readonly List<string> said;

        public RecordMembers(List<string> said) => this.said = said;

        public void SetLevel(Member member, int level) => said.Add($"{member.Name} gets level {level}");

        public void RaiseAll(Party party, float level) =>
            said.Add(FormattableString.Invariant($"all get at least level {level}"));

        public void Gain(Member member, int experience) => said.Add($"{member.Name} gains {experience}");

        public bool Learn(Party party, string skill)
        {
            said.Add($"learn {skill}");
            return skill != RecordData.NOTHING;
        }

        public void Forget(Party party, string skill) => said.Add($"forget {skill}");

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int ExperienceAt(float level) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// Notes what is asked of the rules of things, and changes nothing. The effects of a text are one, whose name is
    /// the text.
    /// </summary>
    internal sealed class RecordThings : IThings
    {
        private readonly List<string> said;

        public RecordThings(List<string> said) => this.said = said;

        /// <summary>What <see cref="EffectsOf"/> gives for a member.</summary>
        public Dictionary<Member, Effect[]> On { get; } = new Dictionary<Member, Effect[]>();

        public bool Give(Party party, string name, int count = 1)
        {
            said.Add($"give {count} {name}");
            return name != RecordData.NOTHING;
        }

        public int Take(Party party, string name, int count = 1)
        {
            said.Add($"take {count} {name}");
            return Math.Min(count, party.Count(name));
        }

        public IReadOnlyList<Effect> Effects(string text) => new[] { new Effect(text, 1f) };

        public IReadOnlyList<Effect> EffectsOf(Member member) => On.GetValueOrDefault(member, Array.Empty<Effect>());

        public Slot? SlotOf(GameRecord thing) =>
            thing == null ? (Slot?)null : thing.Name.EndsWith("cell") ? Slot.Shield : Slot.Weapon;

        public bool PutOn(Party party, Member member, Thing carried)
        {
            said.Add($"{member.Name} puts on {carried.Name}, of {carried.Count}");
            return true;
        }

        public void TakeOff(Party party, Member member, Thing worn) =>
            said.Add($"{member.Name} takes off {worn.Name}");

        public bool Affect(Member member, IEnumerable<Effect> effects)
        {
            said.Add($"{string.Join(" and ", effects.Select(effect => effect.Name))} works on {member.Name}");
            return true;
        }

        public void AddNrg(Member member, float amount) =>
            said.Add(FormattableString.Invariant($"{member.Name} gets {amount} NRG"));

        public void SetShields(Member member, int shields) => said.Add($"{member.Name} has {shields} shields up");

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) =>
            throw new NotSupportedException();
    }

    /// <summary>Notes what is asked of the rules of quests, and changes nothing.</summary>
    internal sealed class RecordQuests : IQuests
    {
        private readonly List<string> said;

        public RecordQuests(List<string> said) => this.said = said;

        public void Give(Quests quests, string name) => said.Add($"give quest {name}");

        public void Complete(Story story, string name) => said.Add($"complete {name}");

        public void Cancel(Quests quests, string name) => said.Add($"cancel {name}");

        public bool SetWorth(LevelWorth worth, string name)
        {
            said.Add($"worth of {name}");
            return name != RecordData.NOTHING;
        }

        public IReadOnlyList<Goal> Goals(Quests quests, string area = null) => throw new NotSupportedException();
    }

    /// <summary>Notes what is asked of the rules of shops. Of the shops it only changes which there are.</summary>
    internal sealed class RecordShops : IShops
    {
        private readonly List<string> said;

        public RecordShops(List<string> said) => this.said = said;

        /// <summary>Whether there is anything to trade in a shop.</summary>
        public bool HasTrade { get; set; } = true;

        public void Make(ShopStock shops, string name) => shops.All.Add(new Shop(name));

        public bool Choose(ShopStock shops, string name)
        {
            Shop found = shops.Find(name);
            shops.Active = found ?? shops.Active;
            return found != null;
        }

        public bool Stock(ShopStock shops, string thing, int count)
        {
            said.Add($"stock {count} {thing}");
            return shops.Active != null && thing != RecordData.NOTHING;
        }

        public IShopVisit Visit(Story story) =>
            HasTrade && story.Shops.Active != null ? new RecordVisit(story.Shops.Active) : null;

        public void Leave(ShopStock shops)
        {
            said.Add($"leave {shops.Active?.Name}");
            shops.All.Remove(shops.Active);
            shops.Active = null;
        }
    }

    internal sealed class RecordVisit : IShopVisit
    {
        public RecordVisit(Shop shop) => Shop = shop;

        public Shop Shop { get; }

        public IShopSide Buying => throw new NotSupportedException();

        public IShopSide Selling => throw new NotSupportedException();
    }

    /// <summary>Notes which entries are to run, and does what a test has set for them.</summary>
    internal sealed class RecordRequests : IRequests
    {
        private readonly List<string> said;

        public RecordRequests(List<string> said) => this.said = said;

        /// <summary>What happens while an entry runs.</summary>
        public Action WhenRun { get; set; }

        public void RunEntry(string entry)
        {
            said.Add($"entry {entry}");
            WhenRun?.Invoke();
        }

        public void RunLine(string line) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }
}

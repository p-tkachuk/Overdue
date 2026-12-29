using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The numbers of effects, other ones than the game's: time between two workings 2 seconds, poison 6, burn 8. Each
    /// status has another number for harm.
    /// </summary>
    internal sealed class FightData : IGameRecords
    {
        public static readonly IReadOnlyDictionary<string, float> TIMES = new Dictionary<string, float>
        {
            ["slow"] = 3f, ["poison"] = 6f, ["freeze"] = 4f, ["burn"] = 8f, ["bane"] = 5f, ["winky"] = 7f,
            ["nuts"] = 9f, ["psyslave"] = 10f, ["color_stun"] = 11f, ["fatimascreen"] = 12f, ["myssphere"] = 13f,
            ["firefury"] = 14f, ["stealth"] = 15f,
        };

        private readonly GameRecord record;

        public FightData()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["timed_effect_period"] = "2000",
                ["slow_damage_base_damage"] = "3.0",
                ["poison_damage_base_damage"] = "2.0",
                ["freeze_damage_base_damage"] = "4.0",
                ["burn_damage_base_damage"] = "0.5",
                ["bane_damage_base_damage"] = "5.0",
                ["winky_damage_base_damage"] = "6.0",
                ["nuts_damage_base_damage"] = "7.0",
                ["psyslave_damage_base_damage"] = "8.0",
            };
            foreach (KeyValuePair<string, float> one in TIMES)
            {
                string key = one.Key == "color_stun" ? "colorstun" : one.Key;
                values.Add(key + "_timer_base_value", (one.Value * 1000).ToString("0"));
            }

            record = new GameRecord("Global_Default_Values", RecordKind.Object, values);
        }

        /// <summary>False while the game's data has not been read.</summary>
        public bool IsThere { get; set; } = true;

        public IReadOnlyCollection<GameRecord> All => IsThere ? new[] { record } : new GameRecord[0];

        public GameRecord Find(string name) =>
            IsThere && string.Equals(name, record.Name, StringComparison.OrdinalIgnoreCase) ? record : null;
    }

    /// <summary>
    /// Works figures out in a way of its own: an effect that adds to a figure or takes from it does so by its amount.
    /// </summary>
    internal sealed class FightMembers : IMembers
    {
        public BattleFigures Figures(Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects)
        {
            Effect[] all = effects.ToArray();
            int might = (int)attributes.Might;
            return new BattleFigures(
                might + Of(all, "beat"),
                might + 12 + Of(all, "block"),
                might + 24 + mindBonus + Of(all, "mysbeat"),
                might + 36 + mindBonus + Of(all, "mysblock"),
                might + 48 + bodyBonus + Of(all, "beefiness"),
                (int)attributes.Agility + bodyBonus + Of(all, "beatspeed"));
        }

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int ExperienceAt(float level) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void Gain(Member member, int experience) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();

        private static int Of(Effect[] effects, string figure) => (int)effects.Sum(one =>
            one.Name == "add_" + figure ? one.Amount : one.Name == "remove_" + figure ? -one.Amount : 0f);
    }

    /// <summary>Reads texts of effects, and does nothing else.</summary>
    internal sealed class FightThings : IThings
    {
        public IReadOnlyList<Effect> Effects(string text) => text
            .Split(';')
            .Select(one => one.Split('='))
            .Select(one => new Effect(one[0], one.Length > 1 ? float.Parse(one[1]) : 0f))
            .ToList();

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
}

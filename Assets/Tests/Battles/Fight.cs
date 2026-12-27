using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle whose fighters stand nowhere. Everybody begins with 500 of 1000 health, 40 of 100 NRG, 10 of
    /// 200 bouge, a Speed of 60 and half a gauge.
    /// </summary>
    internal sealed class Fight
    {
        public const int SEED = 7;

        private static readonly FightData DATA = new FightData();

        private Fighter hero;

        public Fight(int seed = SEED)
        {
            Effects = EffectsUnderTest.Make(DATA, new FightThings(), new FightMembers(), new Dice(seed));
            Twin = new Dice(seed);
        }

        public IFighterEffects Effects { get; }

        /// <summary>Throws the same as the dice of the battle, so that a test knows what they have said.</summary>
        public Dice Twin { get; }

        public Battle Battle { get; } = new Battle("cellar1", null, null);

        /// <summary>One of the party with nothing else to him.</summary>
        public Fighter Hero => hero ??= Add(Side.Party);

        public static Effect[] Read(string effects) => new FightThings().Effects(effects).ToArray();

        public Fighter Add(Side side, float speed = 60f, float health = 500f)
        {
            var member = new Member("somebody")
            {
                Attributes = new Attributes(21f, speed, 0f),
                Health = health,
                MostHealth = 1000f,
                Nrg = 40f,
                MostNrg = 100f,
                Bouge = 10f,
                MostBouge = 200f,
                Level = 10,
            };
            var record = new GameRecord("Cook", RecordKind.Monster, new Dictionary<string, string>());
            var fighter = new Fighter(member, record, side, Battle.Fighters.Count, null) { Gauge = 0.5f };
            Battle.Fighters.Add(fighter);
            return fighter;
        }

        /// <returns>What counts as done, as a text.</returns>
        public string Put(Fighter on, string effects, bool lasts = false) =>
            Text(Effects.Put(on, Read(effects), lasts));

        /// <summary>Lets time go by in steps of this length, and gives what has been shown.</summary>
        public List<EffectTick> Advance(float seconds, float step = 0.125f)
        {
            var ticks = new List<EffectTick>();
            for (int left = (int)Math.Round(seconds / step); left > 0; left--)
            {
                Effects.Advance(Battle, step, ticks);
            }

            return ticks;
        }

        /// <summary>The names of what is on somebody, in its order.</summary>
        public static string On(Fighter fighter) => string.Join(" ", fighter.Effects.Select(one => one.Name));

        public static EffectOn Find(Fighter fighter, string effect) =>
            fighter.Effects.Single(one => one.Name == effect);

        public static string Text(IEnumerable<Effect> effects) =>
            string.Join(";", effects.Select(one => $"{one.Name}={one.Amount}"));

        public static string Text(IEnumerable<EffectTick> ticks) =>
            string.Join(" ", ticks.Select(one => $"{one.Effect}{one.Damage}"));
    }
}

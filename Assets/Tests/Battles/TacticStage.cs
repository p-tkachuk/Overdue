using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle. Its spots are written with their ways, such as "1: 2 3". Who is in it is known by a name and
    /// the number of his spot. The one who chooses is the Rat, an enemy, if a test does not say otherwise.
    /// </summary>
    internal sealed class TacticStage
    {
        public const int SEED = 5;

        private readonly Level level = new Level(null);

        public TacticStage(params string[] spots)
        {
            List<Block> blocks = spots.Select(SpotBlock).ToList();
            Block arena = MakeBlock(BlockKind.Arena, 0, new Way[0]);
            Battle = new Battle("cellar1", level, new BattleLayout(blocks.Append(arena).ToList()));
            foreach (Block block in blocks)
            {
                Battle.Spots.Add(new Spot(block, level.Add(null)));
            }

            Tactician = Make(SEED);
        }

        public Battle Battle { get; }

        public TacticField Field { get; } = new TacticField();

        /// <summary>The numbers of the dialogs. One that is not here is 0.</summary>
        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public ITactician Tactician { get; private set; }

        public Fighter Rat => Battle.Fighters.First(one => one.Member.Name == "Rat");

        /// <summary>Begins anew with dice that throw the row of this number.</summary>
        public TacticStage Throw(int seed)
        {
            Tactician = Make(seed);
            return this;
        }

        /// <summary>Draws moves with these numbers in turn, and throws the dice for all else.</summary>
        public TacticStage Draw(params float[] shares)
        {
            int asked = 0;
            Tactician = Make(SEED, () => shares[asked++]);
            return this;
        }

        /// <param name="spot">0 for somebody without one.</param>
        /// <param name="words">Keys and values of his block in turn; none for somebody without a block.</param>
        public Fighter Add(string name, int spot, Side side = Side.Party, float health = 50f, params string[] words)
        {
            int number = 100 + Battle.Fighters.Count;
            var member = new Member(name) { Health = health, MostHealth = 200f };
            var record = new GameRecord(name, RecordKind.Monster, new Dictionary<string, string>());
            Block block = words.Length == 0 ? null : MakeBlock(BlockKind.Fighter, number, new Way[0], words);
            var one = new Fighter(member, record, side, number, block) { Spot = Battle.SpotOf(spot) };
            Battle.Fighters.Add(one);
            return one;
        }

        public Fighter AddRat(int spot = 1, float health = 50f) => Add("Rat", spot, Side.Enemy, health);

        /// <summary>The name of who is on the spot at which it is aimed, or the spot's number, or "nobody".</summary>
        public string Find(Aim aim, Fighter who = null)
        {
            Spot spot = Tactician.Find(Battle, who ?? Rat, aim);
            return spot == null ? "nobody" : Battle.At(spot)?.Member.Name ?? spot.Block.Number.ToString();
        }

        /// <summary>The first words of the moves that are chosen, parted by blanks.</summary>
        public string Choose(params Rule[] rules) =>
            string.Join(" ", Tactician.Choose(Battle, Rat, new Tactics(rules)).Select(move => move.Words[0]));

        public bool Holds(Condition condition) => Choose(Rule(condition, "yes")) == "yes";

        /// <summary>A rule with moves such as "2:bite", whose share is 2; without a number it is 0.</summary>
        public static Rule Rule(Condition condition, params string[] moves) => Rule(new[] { condition }, false, moves);

        public static Rule Rule(Condition[] conditions, bool isAnyEnough, params string[] moves) =>
            new Rule(conditions, isAnyEnough, moves.Select(MakeMove).ToList(), new Rule[0]);

        public static Rule Outer(Condition condition, params Rule[] inner) =>
            new Rule(new[] { condition }, false, new Move[0], inner);

        public static Condition Always() => new Condition(Topic.Always, Comparison.Equal, 0, null);

        public static Condition Never() => When(Topic.Health, Comparison.Less, 0);

        public static Condition When(Topic topic, Comparison comparison, int number, string variable = null) =>
            new Condition(topic, comparison, number, variable);

        public static void Put(Fighter who, string effect) => who.Effects.Add(new EffectOn(effect, 1f, true));

        private static Move MakeMove(string text)
        {
            string[] parts = text.Split(':');
            int share = parts.Length > 1 ? int.Parse(parts[0]) : 0;
            return new Move(MoveKind.Invoke, share, default, new[] { parts[parts.Length - 1] });
        }

        private static Block SpotBlock(string text)
        {
            string[] parts = text.Split(':');
            string[] ways = (parts.Length > 1 ? parts[1] : string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return MakeBlock(
                BlockKind.Spot, int.Parse(parts[0]), ways.Select(to => new Way(int.Parse(to), null)).ToArray());
        }

        private static Block MakeBlock(BlockKind kind, int number, Way[] ways, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["uid"] = number.ToString() };
            for (int at = 0; at < words.Length; at += 2)
            {
                all[words[at]] = words[at + 1];
            }

            return new Block(kind, number, Vector3.Zero, Vector3.Zero, new string[0], ways, all);
        }

        private ITactician Make(int seed, Func<float> share = null) => TacticianUnderTest.Make(
            Field, name => Numbers.TryGetValue(name, out double number) ? number : 0.0, new Dice(seed), share);
    }
}

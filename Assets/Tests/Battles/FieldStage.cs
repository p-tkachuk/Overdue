using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle in a level with a floor at height 0, and whatever solids a test puts on it. The spots are
    /// written as "1 0 0 0" (number and place), with the ways behind a colon: "1 0 0 0: 2 3".
    /// </summary>
    internal sealed class FieldStage
    {
        public const float HIGH = 64f;

        private static readonly Dictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private readonly List<Block> blocks = new List<Block>();
        private Battle battle;

        public FieldStage(params Solid[] solids)
            : this(null, solids)
        {
        }

        /// <param name="lift">What an entity has for a body; null for no such entity.</param>
        private FieldStage(Solid lift, Solid[] solids)
        {
            var map = new MapOfBodies(solids.Append(MadeUpSolids.Floor(0f)).ToArray());
            Level = new Level(map);
            if (lift != null)
            {
                Entity entity = Level.Add(NO_WORDS);
                entity.Look.Body = map.Add(lift);
                entity.Stops = Stops.Body;
            }

            Level.Space = new Spaces().Enter(Level);
        }

        public static FieldStage WithLift(Solid lift) => new FieldStage(lift, new Solid[0]);

        /// <summary>A battle with these spots, which are laid already.</summary>
        public static FieldStage With(params string[] spots)
        {
            var stage = new FieldStage();
            stage.AddSpots(spots);
            stage.Lay();
            return stage;
        }

        public IField Field { get; } = FieldUnderTest.Make();

        public Level Level { get; }

        public Battle Battle => battle ??= new Battle(
            "cellar1", Level, new BattleLayout(blocks.Append(MakeBlock(BlockKind.Arena, 0, Vector3.Zero)).ToList()));

        public void AddSpots(params string[] spots)
        {
            foreach (string spot in spots)
            {
                string[] parts = spot.Split(':');
                float[] numbers = Numbers(parts[0]).ToArray();
                AddSpot(
                    (int)numbers[0], new Vector3(numbers[1], numbers[2], numbers[3]),
                    parts.Length > 1 ? Numbers(parts[1]).Select(number => (int)number).ToArray() : new int[0]);
            }
        }

        /// <param name="words">Keys and values in turn.</param>
        public void AddSpot(int number, Vector3 place, int[] ways, float yaw = 0f, params string[] words) =>
            blocks.Add(MakeBlock(BlockKind.Spot, number, place, ways, yaw, words));

        public void AddFighterBlock(int number) => blocks.Add(MakeBlock(BlockKind.Fighter, number, Vector3.Zero));

        public void Lay() => Field.Lay(Battle);

        public Spot Spot(int number) => Battle.SpotOf(number);

        /// <summary>Somebody with a box of 32 by 32 by 64 over where he stands, who is in no battle.</summary>
        public Entity AddBody(Vector3 place, float height = HIGH)
        {
            Entity body = Level.Add(NO_WORDS);
            body.PutAt(place, Vector3.Zero);
            body.Lowest = new Vector3(-16f, -16f, 0f);
            body.Highest = new Vector3(16f, 16f, height);
            body.Stops = Stops.Box;
            return body;
        }

        /// <summary>A fighter with a body who stands on a spot.</summary>
        public Fighter AddFighter(int spot, Side side = Side.Enemy, float health = 50f)
        {
            Fighter fighter = AddFighterWithoutBody(spot, side, health);
            fighter.Body = AddBody(fighter.Spot.Place);
            return fighter;
        }

        public Fighter AddFighterWithoutBody(int spot, Side side = Side.Enemy, float health = 50f)
        {
            var record = new GameRecord("Rat", RecordKind.Object, NO_WORDS);
            var fighter = new Fighter(new Member("Rat") { Health = health }, record, side, 90, null)
            {
                Spot = Spot(spot),
            };
            Battle.Fighters.Add(fighter);
            return fighter;
        }

        public bool IsClear(int from, int to, Fighter through = null) =>
            Field.IsClear(Battle, Spot(from), Spot(to), through);

        public bool CanShoot(int from, int to) => Field.CanShoot(Battle, Spot(from), Spot(to));

        /// <summary>The numbers of a path, such as "2 5"; "none" when there is none.</summary>
        public string Path(int from, int to)
        {
            IReadOnlyList<Spot> path = Field.PathTo(Battle, Spot(from), Spot(to));
            return path == null ? "none" : string.Join(" ", path.Select(spot => spot.Block.Number));
        }

        private static IEnumerable<float> Numbers(string text) =>
            text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(float.Parse);

        private static Block MakeBlock(
            BlockKind kind, int number, Vector3 place, int[] ways = null, float yaw = 0f, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["uid"] = number.ToString() };
            for (int at = 0; at < words.Length; at += 2)
            {
                all[words[at]] = words[at + 1];
            }

            return new Block(
                kind, number, place, new Vector3(10f, yaw, 20f), new string[0],
                (ways ?? new int[0]).Select(to => new Way(to, null)).ToList(), all);
        }
    }
}

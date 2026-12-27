using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle around the middle of a level that has only the solids that a test gives it. Its cylinder is 256
    /// wide to each side and high, and its spots 1 to 4 lie 100 units from the middle, at the yaws 0, 90, 180 and 270,
    /// 32 units below it. It has begun, and the view was far away before. The leader stands at the middle.
    /// </summary>
    internal sealed class BattleViewStage
    {
        /// <summary>A sixtieth of a second.</summary>
        public const float FRAME = 1f / 60f;

        /// <summary>Frames after which the view stands where it is to be.</summary>
        public const int LONG = 1200;

        private static readonly Eye BEFORE = new Eye(new Vector3(1000f, 0f, 0f), new Vector3(10f, 180f, 0f), 90f);

        private readonly Lens lens = new Lens();
        private readonly string[] ofArena;
        private readonly Dictionary<int, string[]> ofSpots = new Dictionary<int, string[]>();

        /// <param name="ofArena">Words of the arena and their values in turn.</param>
        public BattleViewStage(params string[] ofArena)
            : this(new Solid[0], ofArena)
        {
        }

        public BattleViewStage(Solid[] solids, params string[] ofArena)
        {
            this.ofArena = ofArena;
            View = BattleViewUnderTest.Make(Views, Holds, lens);
            Level = new Level(new MapOfBodies(solids));
            Level.Leader = Add(Vector3.Zero);
            Level.Space = new Spaces().Enter(Level);
            Holds.Take(Holder.Battle, Things.View);
        }

        public Views Views { get; } = new Views();

        public Holds Holds { get; } = new Holds();

        public IBattleView View { get; }

        public Level Level { get; }

        public Battle Battle { get; private set; }

        /// <summary>What is shown.</summary>
        public Eye Eye => Views[Holder.Battle];

        /// <summary>The yaw at which the view stands, seen from a middle.</summary>
        public float YawOfPlace(Vector3 middle = default) => YawOf(Eye.Place - middle);

        public static float YawOf(Vector3 way) => MathF.Atan2(way.Y, way.X) * 180f / MathF.PI;

        /// <summary>How far apart two angles are, the shorter way round.</summary>
        public static float Apart(float angle, float other) => MathF.Abs(MathF.IEEERemainder(angle - other, 360f));

        /// <summary>Words of a spot and their values in turn. To be said before the battle begins.</summary>
        public BattleViewStage WithSpot(int number, params string[] words)
        {
            ofSpots[number] = words;
            return this;
        }

        public BattleViewStage Begin() => Begin(BEFORE);

        public BattleViewStage Begin(Eye from, Vector3 middle = default)
        {
            var blocks = new List<Block> { MakeBlock(BlockKind.Arena, 0, middle, ofArena) };
            for (int number = 1; number <= 4; number++)
            {
                float angle = (number - 1) * MathF.PI / 2f;
                var way = new Vector3(MathF.Cos(angle) * 100f, MathF.Sin(angle) * 100f, -32f);
                string[] words = ofSpots.TryGetValue(number, out string[] own) ? own : new string[0];
                blocks.Add(MakeBlock(BlockKind.Spot, number, middle + way, words));
            }

            Battle = new Battle("cellar1", Level, new BattleLayout(blocks));
            foreach (Block block in blocks.Skip(1))
            {
                Battle.Spots.Add(new Spot(block, Add(block.Place)));
            }

            View.Begin(Battle, from);
            return this;
        }

        public Spot Spot(int number) => Battle.SpotOf(number);

        public BattleViewStage Frames(int count, float seconds = FRAME)
        {
            for (; count > 0; count--)
            {
                View.Frame(seconds);
            }

            return this;
        }

        /// <summary>A scene has the view from here on, and looks from somewhere.</summary>
        public void ShowScene(Vector3 from)
        {
            Holds.Take(Holder.Scene, Things.View);
            Views[Holder.Scene] = new Eye(from, new Vector3(5f, 5f, 5f), 40f);
        }

        /// <summary>Another angle of view than 90.</summary>
        public void Narrow(float angle) => lens.Set(angle);

        private Entity Add(Vector3 place)
        {
            Entity entity = Level.Add(new Dictionary<string, string>());
            entity.PutAt(place, Vector3.Zero);
            return entity;
        }

        private static Block MakeBlock(BlockKind kind, int number, Vector3 place, string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int at = 0; at < words.Length; at += 2)
            {
                all[words[at]] = words[at + 1];
            }

            return new Block(kind, number, place, Vector3.Zero, new string[0], new Way[0], all);
        }

        private sealed class Lens : ILens
        {
            public float Angle { get; private set; } = 90f;

            public void Set(float angle, float seconds = 0f, bool isSmooth = false) => Angle = angle;
        }
    }
}

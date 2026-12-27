using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle in a level with a flat floor at height 0. Vex leads the party, Oona and Brill walk with her,
    /// and Tully is in the level too. Everything around the piece is a stand-in, and says what it was asked.
    /// </summary>
    internal sealed class BodyStage : IHands
    {
        private readonly List<Block> blocks = new List<Block>();
        private readonly StandInMaker maker = new StandInMaker();
        private int number = 100;
        private Battle battle;

        public BodyStage()
        {
            Level = new Level(null);
            Ground = new FlatGround(Level);
            Level.Space = Ground;
            Walks = new WalksOnCall(Level);
            Level.Add(new Dictionary<string, string> { ["classname"] = "worldspawn" });
            Vex = AddToLevel("character_vex", new Vector3(0f, 0f, 0f));
            Oona = AddToLevel("character_oona", new Vector3(-40f, 0f, 0f));
            Brill = AddToLevel("character_brill", new Vector3(-80f, 0f, 0f));
            Tully = AddToLevel("character_tully", new Vector3(-900f, 0f, 0f));
            Level.Leader = Vex;
            Level.Companions[0] = Oona;
            Level.Companions[1] = Brill;
            Stage = BattleStageUnderTest.Make(maker, maker, maker, maker, this, line => Log.Add(line));
        }

        public IStage Stage { get; }

        public Level Level { get; }

        public FlatGround Ground { get; }

        public WalksOnCall Walks { get; }

        public Entity Vex { get; }

        public Entity Oona { get; }

        public Entity Brill { get; }

        public Entity Tully { get; }

        public List<string> Log { get; } = new List<string>();

        /// <summary>What was put into hands: the thing's class and spot, the holder's class and spot.</summary>
        public List<string> Held { get; } = new List<string>();

        /// <summary>The battle, which begins when it is asked for first. All spots are there by then.</summary>
        public Battle Battle
        {
            get
            {
                if (battle == null)
                {
                    var arena = new Block(
                        BlockKind.Arena, 0, Vector3.Zero, Vector3.Zero, new string[0], new Way[0],
                        new Dictionary<string, string>());
                    battle = new Battle("cellar1", Level, new BattleLayout(blocks.Append(arena).ToList()));
                    foreach (Spot spot in blocks.Select(MakeSpot))
                    {
                        battle.Spots.Add(spot);
                    }

                    Stage.Begin(battle, Walks);
                }

                return battle;
            }
        }

        /// <summary>A spot of the layout; it has to be added before anybody comes.</summary>
        public void AddSpot(int number, Vector3 place, float yaw = 0f) =>
            blocks.Add(new Block(
                BlockKind.Spot, number, place, new Vector3(0f, yaw, 0f), new string[0], new Way[0],
                new Dictionary<string, string>()));

        public Spot Spot(int number) => Battle.SpotOf(number);

        /// <summary>Somebody or something in the level, with the look of its class.</summary>
        /// <param name="words">Keys and values in turn.</param>
        public Entity AddToLevel(string className, Vector3 place, params string[] words)
        {
            Entity one = maker.Make(Level, StandInMaker.Words(words, className), place, Vector3.Zero);
            maker.Made.Clear();
            return one;
        }

        /// <summary>One of the party who has not been brought yet.</summary>
        public Fighter Member(string name, Spot spot = null, float health = 10f, params string[] worn)
        {
            var member = new Member(name) { Health = health };
            foreach (string thing in worn)
            {
                member.Worn.Add(new Thing(thing));
            }

            return Add(new Fighter(member, maker.Find(name), Side.Party, number++, null) { Spot = spot });
        }

        /// <summary>Another one who has not been brought yet.</summary>
        /// <param name="record">See <see cref="StandInMaker.Find"/>. With the mark "friend" he helps the party.</param>
        /// <param name="words">Those of his block, keys and values in turn.</param>
        public Fighter Other(string record, Spot spot = null, float health = 10f, params string[] words) =>
            Other(record, spot, health, new Vector3(100f, 0f, 0f), 0f, words);

        public Fighter Other(
            string record, Spot spot, float health, Vector3 place, float yaw, params string[] words)
        {
            var block = new Block(
                BlockKind.Fighter, number, place, new Vector3(5f, yaw, 6f), new[] { record }, new Way[0],
                StandInMaker.Words(words, record));
            Side side = record.EndsWith(" friend") ? Side.Friend : Side.Enemy;
            return Add(new Fighter(
                new Member(record) { Health = health }, maker.Find(record), side, number++, block)
            {
                Spot = spot,
            });
        }

        /// <summary>One who comes later, without a block.</summary>
        public Fighter Late(string record, Spot spot, Entity body = null) =>
            Add(new Fighter(
                new Member(record) { Health = 10f }, maker.Find(record), Side.Enemy, number++, null)
            {
                Spot = spot,
                Body = body,
            });

        /// <summary>Brings somebody, who has to come.</summary>
        public Fighter Bring(Fighter who)
        {
            if (!Stage.Bring(who))
            {
                throw new InvalidOperationException($"{who.Member.Name} did not come.");
            }

            return who;
        }

        /// <summary>What was made while the level runs, by class, place and angles.</summary>
        public IReadOnlyList<string> Made => maker.Made;

        public void Hold(Entity thing, string ownSpot, Entity holder, string spot) =>
            Held.Add($"{thing.Words["classname"]} {ownSpot} {holder.Words["classname"]} {spot}");

        public bool Has(Entity one) => Level.Find(one.Number) == one;

        /// <summary>The one of a class who is in the level; null for nobody.</summary>
        public Entity OfClass(string className) =>
            Level.Entities.FirstOrDefault(one => one.Words != null && one.Words["classname"] == className);

        private Fighter Add(Fighter who)
        {
            Battle.Fighters.Add(who);
            return who;
        }

        private Spot MakeSpot(Block block)
        {
            Entity entity = Level.Add(new Dictionary<string, string> { ["classname"] = "spot" });
            entity.PutAt(block.Place, block.Angles);
            return new Spot(block, entity);
        }
    }
}

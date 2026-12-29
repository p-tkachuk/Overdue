using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle. Its spots have the numbers 1 to 5. Ways lead from 1 to 2, 3 and 9, which no spot has, and from
    /// 2 to 1. Vex of the party stands on 1, the rat Gnaw on 2 and the rat Nib on 3. All that is asked of others is
    /// written into a diary.
    /// </summary>
    internal sealed class DeedStage
    {
        private int number = 100;

        public DeedStage(int seed = 1)
        {
            Scenes = new ScenesOnCall(Diary);
            Ground = new DeedGround(Diary);
            Blows = new BlowsOnCall(Diary);
            Course = new DeedCourse(Diary);
            Level = new Level(null);
            Level.Add(DeedData.Words("classname", "worldspawn"));
            var blocks = new List<Block>
            {
                SpotBlock(1, new Way(2, null), new Way(3, null), new Way(9, null)),
                SpotBlock(2, new Way(1, null)),
                SpotBlock(3),
                SpotBlock(4),
                SpotBlock(5),
                new Block(
                    BlockKind.Arena, 0, Vector3.Zero, Vector3.Zero, new string[0], new Way[0], DeedData.Words()),
            };
            Battle = new Battle("cellar1", Level, new BattleLayout(blocks));
            foreach (Block block in blocks.Where(one => one.Kind == BlockKind.Spot))
            {
                Entity entity = Level.Add(DeedData.Words("classname", "spot"));
                entity.PutAt(block.Place, Vector3.Zero);
                Battle.Spots.Add(new Spot(block, entity));
            }

            Dice = new Dice(seed);
            Deeds = DeedsUnderTest.Make(
                Scenes, Ground, Ground, Blows, Blows, Ground, Ground, Data, Data, Data, new SoundsNoted(Diary), Dice,
                Files, Choices, line => Log.Add(line));
            Deeds.Begin(new Story(), Battle, Course, Course);
            Vex = Add("Vex", Side.Party, "character_vex", 1);
            Gnaw = Add("Gnaw", Side.Enemy, "monster_rat", 2);
            Nib = Add("Nib", Side.Enemy, "monster_rat", 3);
        }

        public IDeeds Deeds { get; }

        public Dice Dice { get; }

        public Level Level { get; }

        public Battle Battle { get; }

        public Fighter Vex { get; }

        public Fighter Gnaw { get; }

        public Fighter Nib { get; }

        public ScenesOnCall Scenes { get; }

        public DeedGround Ground { get; }

        public BlowsOnCall Blows { get; }

        public DeedData Data { get; } = new DeedData();

        /// <summary>The scripts that there are, for who asks before he plays one.</summary>
        public MadeUpFiles Files { get; } = new MadeUpFiles();

        public Choices Choices { get; } = new Choices();

        public DeedCourse Course { get; }

        public List<string> Diary { get; } = new List<string>();

        public List<string> Log { get; } = new List<string>();

        /// <summary>How many deeds were said to be over.</summary>
        public int Ended { get; private set; }

        /// <summary>The numbers that rise: harm as it is, help in brackets, all else with its kind.</summary>
        public string Rising => string.Join(" ", Battle.Rising.Select(Shown));

        public Spot Spot(int number) => Battle.SpotOf(number);

        public void End() => Ended++;

        /// <summary>Somebody new in the battle.</summary>
        /// <param name="marks">Of his record, keys and values in turn.</param>
        public Fighter Add(string name, Side side, string className, int spot, params string[] marks)
        {
            var member = new Member(name) { Health = 40f, MostHealth = 40f };
            var one = new Fighter(member, Data.Add($"{name}'s record", marks), side, number++, null)
            {
                Spot = Spot(spot),
                Body = Level.Add(DeedData.Words("classname", className)),
            };
            Battle.Fighters.Add(one);
            return one;
        }

        /// <summary>Gives somebody another record, with these keys and values in turn.</summary>
        public Fighter With(Fighter who, params string[] marks)
        {
            Battle.Fighters.Remove(who);
            return Add(who.Member.Name, who.Side, who.Body.Words["classname"], who.Spot.Block.Number, marks);
        }

        /// <summary>Vex strikes somebody, plainly.</summary>
        public void Strike(Fighter at) => Deeds.Do(Turn.Strike(Vex, at), End);

        /// <summary>Somebody makes a move of tactics that is aimed at a spot.</summary>
        public void Do(Fighter who, MoveKind kind, int spot, params string[] words)
        {
            Ground.Aim = Spot(spot);
            Deeds.Do(who, new Move(kind, 0, new Aim(AimKind.AnyEnemy), words), End);
        }

        /// <summary>A move that is aimed at nobody.</summary>
        public void Do(Fighter who, MoveKind kind, params string[] words) =>
            Deeds.Do(who, new Move(kind, 0, new Aim(AimKind.Nobody), words), End);

        /// <summary>Vex uses a thing of the party, or what is no thing any more.</summary>
        public void Use(string item, Fighter at) => Deeds.Do(Turn.Item(Vex, at, Data.Find(item)), End);

        /// <summary>Vex uses a battle skill.</summary>
        public void Skill(string skill, Fighter at) => Skill(Vex, skill, at);

        public void Skill(Fighter who, string skill, Fighter at) =>
            Deeds.Do(Turn.Skill(who, at, Data.Find(skill)), End);

        /// <summary>The battle goes on for so many ticks.</summary>
        public void Tick(int times = 1)
        {
            for (; times > 0; times--)
            {
                Deeds.Tick();
            }
        }

        /// <summary>What the diary has of these beginnings, in its order.</summary>
        public string[] Noted(params string[] beginnings) =>
            Diary.Where(line => beginnings.Any(one => line.StartsWith(one, StringComparison.Ordinal))).ToArray();

        private static string Shown(Rising one)
        {
            string text = $"{one.Over.Member.Name}:{one.Text}";
            return one.Kind == RisingKind.Harm ? text
                : one.Kind == RisingKind.Help ? $"({text})" : $"{one.Kind}({text})";
        }

        private static Block SpotBlock(int number, params Way[] ways) => new Block(
            BlockKind.Spot, number, new Vector3(number * 100f, 0f, 0f), Vector3.Zero, new string[0], ways,
            DeedData.Words());
    }
}

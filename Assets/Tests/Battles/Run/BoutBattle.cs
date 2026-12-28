using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle, "cellar7", with everything around it. Vex leads the party, before him Ora has joined and
    /// behind him Pim; Quill only stands in the level. They fight Gnaw and Blot.
    /// </summary>
    internal sealed class BoutBattle
    {
        public const int SEED = 7;

        /// <summary>The numbers of blocks: the arena, the first spots of the party and those of the others.</summary>
        public const int ARENA = 100, START1 = 11, START2 = 12, START3 = 13, HERS = 21, ITS = 22, FREE = 31;

        private readonly Dictionary<int, Dictionary<string, string>> words =
            new Dictionary<int, Dictionary<string, string>>();

        public BoutBattle(params string[] ofArena)
        {
            Talk = new BoutTalk(Diary);
            Theatre = new BoutTheatre(Diary);
            Stage = new BoutStage(Diary);
            Course = new BoutCourse(Diary);
            foreach (string name in new[] { "Gnaw", "Blot", "Snarl" })
            {
                Know(name);
            }

            Add(BlockKind.Arena, ARENA, ofArena);
            Add(BlockKind.Spot, START3, "message=start3");
            Add(BlockKind.Fighter, 41, "targetname=monster1", "Gnaw");
            Add(BlockKind.Spot, START1, "message=start1");
            Add(BlockKind.Spot, START2, "message=start2");
            Add(BlockKind.Spot, HERS, "message=monster1");
            Add(BlockKind.Fighter, 42, "targetname=Monster2", "Blot");
            Add(BlockKind.Spot, ITS, "message=monster2");
            Add(BlockKind.Spot, FREE, "message=corner");
            Stage.Layouts["cellar7"] = new BattleLayout(Blocks);

            Level = new Level(new BoutMap("cellar"));
            Level.Leader = AddCharacter("Vex", 500);
            Level.Companions[0] = AddCharacter("Ora", 501);
            Level.Companions[1] = AddCharacter("Pim", 502);
            AddCharacter("Quill", 503);
            foreach (string name in new[] { "Ora", "Vex", "Pim" })
            {
                Party.Members.Add(new Member(name) { Health = 50f });
            }

            Party.Leader = Party.Members[1];
            Views[Holder.Walking] = new Eye(Vector3.UnitX, Vector3.Zero, 90f);
            Views[Holder.Talk] = new Eye(Vector3.UnitY, Vector3.Zero, 90f);
            var pieces = new BattlePieces
            {
                Files = Stage, Field = Stage, Stage = Stage, Fighters = Stage, Effects = Stage, View = Stage,
                Turns = Course, Deeds = Course, Spells = Course, Commands = Course, Choice = Course, Screen = Course,
                Results = Course,
            };
            Run = BoutUnderTest.Make(
                pieces, Theatre, Theatre, Theatre, new BoutMusic(Diary, "level's music"),
                new BoutMusic(Diary, "battle's music"), Holds, Views, Clock, new Dice(SEED), Log.Add)
                .Enter(Level, Story, Talk, null, Talk);
        }

        /// <summary>All that was asked of others, in its order.</summary>
        public List<string> Diary { get; } = new List<string>();

        public List<string> Log { get; } = new List<string>();

        public BoutTalk Talk { get; }

        public BoutTheatre Theatre { get; }

        public BoutStage Stage { get; }

        public BoutCourse Course { get; }

        public Level Level { get; }

        public Story Story { get; } = new Story();

        public Party Party => Story.Party;

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        public Clock Clock { get; } = new Clock();

        public IBattlesRun Run { get; }

        /// <summary>The blocks of the layout. They can be changed until the battle begins.</summary>
        public List<Block> Blocks { get; } = new List<Block>();

        /// <summary>The battle that goes on or was the last.</summary>
        public Battle Battle => Course.Battle;

        /// <summary>Its course, as the commands have it.</summary>
        public ICourse Asks => Course.Course;

        public IEnumerable<string> Names => Battle.Fighters.Select(one => one.Member.Name);

        /// <summary>What the battle has taken.</summary>
        public Things Held => new[] { Things.Keys, Things.Pointer, Things.Leader, Things.View }
            .Where(one => Holds.Of(one) == Holder.Battle).Aggregate(Things.None, (all, one) => all | one);

        /// <summary>The words of a block, which can be changed.</summary>
        public Dictionary<string, string> Words(int number) => words[number];

        public Spot Spot(int number) => Battle.SpotOf(number);

        public Fighter Who(string name) => Battle.Fighters.Single(one => one.Member.Name == name);

        public GameRecord Know(string name, string word = "none") => Theatre.Known[name] =
            new GameRecord(name, RecordKind.Monster, new Dictionary<string, string> { [word] = "1" });

        /// <param name="all">Words as "key=value"; what has no sign in it is the name of a record.</param>
        public void Add(BlockKind kind, int number, params string[] all)
        {
            var its = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] word in all.Select(one => one.Split('=')).Where(one => one.Length == 2))
            {
                its[word[0]] = word[1];
            }

            words[number] = its;
            Blocks.Add(new Block(
                kind, number, Vector3.Zero, Vector3.Zero, all.Where(one => !one.Contains('=')).ToList(), new Way[0],
                its));
        }

        /// <summary>What is written down while something is done.</summary>
        public List<string> While(Action what)
        {
            int before = Diary.Count;
            what();
            return Diary.Skip(before).ToList();
        }

        public bool Begin(string words = "7") => Run.Begin(words);

        /// <summary>Begins the battle, has everybody arrive, and forgets what was written down.</summary>
        public void Fight()
        {
            Begin();
            AllArrive();
            Diary.Clear();
        }

        public void AllArrive()
        {
            foreach (string name in Names.ToArray())
            {
                Stage.Arrive(name);
            }
        }

        private Entity AddCharacter(string name, int number) =>
            Level.Add(number, new Dictionary<string, string>
            {
                ["classname"] = "character_" + name.ToLowerInvariant(),
            });
    }
}

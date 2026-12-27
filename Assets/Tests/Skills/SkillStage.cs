using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with the world, number 0, and the leader, number 1, whose variable is "hero". Whoever is added has a
    /// variable for his number too. The records are "Old Ring", a thing, "Red Mite", a bug, and "Iron Box", a chest.
    /// </summary>
    internal sealed class SkillStage
    {
        public static readonly Vector3 HOME = new Vector3(10f, 20f, 100f);

        private const float FRAME = 0.05f;

        private readonly ISkills skills;
        private readonly List<Cutout> cutouts = new List<Cutout>();
        private ISkillsRun run;

        /// <param name="isEntered">Whether a level has been entered.</param>
        public SkillStage(bool isEntered = true)
        {
            Walks = new SkillWalks(Said);
            Drops = new SkillDrops(Said);
            Bugs = new SkillBugs(Said);
            Records.Add("Old Ring");
            Records.Add("Red Mite", type: "BugOfHills");
            Records.Add("Iron Box", "Old Ring", type: "chest");
            Settings.Add("forcecursormode", "0");
            skills = SkillsUnderTest.Create(
                Records, Drops, Bugs, Painter, Settings, Keys, new SkillMachine(Said), Clock, Holds, Dialogs, Console,
                line => Logged.Add(line));
            Level = NewLevel();
            if (isEntered)
            {
                Enter();
            }
        }

        /// <summary>All that was asked of other parts, in its order, but for the lines of the view.</summary>
        public List<string> Said { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Story Story { get; } = new Story();

        public SkillRecords Records { get; } = new SkillRecords();

        public SkillSettings Settings { get; } = new SkillSettings();

        public SkillKeys Keys { get; } = new SkillKeys();

        public SkillPainter Painter { get; } = new SkillPainter();

        public SkillDialogs Variables { get; } = new SkillDialogs();

        public SkillAhead Ahead { get; } = new SkillAhead();

        public SkillTable Dialogs { get; } = new SkillTable();

        public SkillTable Console { get; } = new SkillTable();

        public SkillWalks Walks { get; }

        public SkillDrops Drops { get; }

        public SkillBugs Bugs { get; }

        public Level Level { get; private set; }

        public Entity Hero => Level.Find(1);

        /// <summary>What is written on the screen now.</summary>
        public string Screen
        {
            get
            {
                Painter.Written.Clear();
                run.Paint(cutouts);
                return string.Join(", ", Painter.Written);
            }
        }

        public void Enter() => run = skills.Enter(Level, Story, Variables, Walks, Ahead);

        public void Leave() => skills.Leave();

        /// <summary>Goes to another level like the first one.</summary>
        public void GoOn()
        {
            Level = NewLevel();
            Enter();
        }

        /// <summary>A pickup with a message.</summary>
        public Entity AddThing(string message, Vector3 place, params string[] more) =>
            Add(Nature.Pickup, place, message, more);

        public Entity AddChest(Vector3 place, params string[] more) => Add(Nature.Chest, place, "iron box", more);

        /// <param name="nature">Null for one that the game's table does not have.</param>
        /// <param name="message">Null for none.</param>
        /// <param name="more">Further words, each key before its value.</param>
        public Entity Add(Nature? nature, Vector3 place, string message, params string[] more)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = "thing" };
            if (message != null)
            {
                words["message"] = message;
            }

            for (int index = 0; index < more.Length; index += 2)
            {
                words[more[index]] = more[index + 1];
            }

            EntityKind kind = nature == null ? null : new EntityKind("thing", nature.Value);
            Entity made = Level.Add(words, kind);
            made.PutAt(place, Vector3.Zero);
            return made;
        }

        public void PickUp(Entity thing) => run.PickUp(thing);

        /// <summary>Has the leader pick something up, go there and grab, and so many ticks go by after that.</summary>
        public void Grab(Entity thing, int ticks)
        {
            PickUp(thing);
            Tick();
            Walks.Arrive();
            Tick(1 + ticks);
        }

        /// <summary>Runs a line of a dialog.</summary>
        public void Say(string line) => Dialogs.Run(new SkillCall(line, Variables));

        /// <summary>Runs a line of the console.</summary>
        public void Tell(string line) => Console.Run(new SkillCall(line, Variables));

        public void Tick(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                Level.Ticks++;
                run.Tick();
            }
        }

        /// <summary>A tick in which others have done something before, as the walks do.</summary>
        public void Tick(Action before)
        {
            Level.Ticks++;
            before();
            run.Tick();
        }

        /// <summary>As many frames as fit into a time of the game.</summary>
        public void Frames(float seconds)
        {
            for (int frame = 0; frame < MathF.Round(seconds / FRAME); frame++)
            {
                Clock.Advance(FRAME, isStill: false, isBattleStill: false);
                run.Frame();
            }
        }

        /// <summary>A frame in which the game stands still, however long it is.</summary>
        public void StillFrame(float seconds)
        {
            Clock.Advance(seconds, isStill: true, isBattleStill: false);
            run.Frame();
        }

        private Level NewLevel()
        {
            var level = new Level(new SkillMap()) { Ticks = 100 };
            level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
            level.Leader = level.Add(
                1, new Dictionary<string, string> { ["classname"] = "character_hero" },
                new EntityKind("character_hero", Nature.Member));
            level.Leader.PutAt(HOME, new Vector3(5f, 30f, 0f));
            level.Leader.Lowest = new Vector3(-10f, -10f, -20f);
            level.Leader.Highest = new Vector3(10f, 10f, 60f);
            Variables.Set("hero", 1);
            return level;
        }
    }
}

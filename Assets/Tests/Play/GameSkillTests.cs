using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the party picks up in the whole game, and where a dialog puts the pointer.</summary>
    public sealed class GameSkillTests
    {
        private const float FRAME = 0.05f;

        private Parts parts;
        private Game game;
        private Entity ring;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Line("AI_GrabEntity PlayerChar0 hero"), Command.Line("AI_ReleaseEntity hero"))
                .Switch("1:2", Command.Line("pickup_getitem hero 1:7"))
                .Switch("1:3", Command.Console("setmousepos 10 -40"))
                .Bytes();
            files.All["objects/things.gdb"] = GameText.ENCODING.GetBytes("#object Old Ring\n{\n\ttype string \"item\"\n}\n");
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            var story = new Story();
            story.Party.Members.Add(new Member("Boots"));
            story.Party.Leader = story.Party.Members[0];
            game.Begin(story);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void TheLeaderGoesToAThingAndTakesIt()
        {
            Enter();
            Entity hero = game.Level.Leader;
            parts.Console.Add("invoke 1:2");
            Pass(0.5f);
            Assert.That(game.Story.Party.Things[0].Name, Is.EqualTo("Old Ring"));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(game.Level.Find(ring.Number), Is.SameAs(ring));

            Pass(10f);
            Assert.That(game.Level.Find(ring.Number), Is.Null);
            Assert.That(Vector3.Distance(hero.Place, ring.Place), Is.LessThan(60f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Story.Gone.All, Has.Count.EqualTo(1));
        }

        [Test]
        public void ThePointerIsWhereADialogPutsItAndAppHearsOfItOnce()
        {
            Enter();
            Pass(FRAME);
            Assert.That(game.TakePointerMove(), Is.Null);

            parts.Console.Add("invoke 1:3");
            while (game.Pointer.Place != new Vector2(330f, 200f))
            {
                Pass(FRAME);
                Assert.That(game.Clock.Now, Is.LessThan(2.0));
            }

            Assert.That(game.TakePointerMove(), Is.EqualTo(new Vector2(330f, 200f)));
            Assert.That(game.TakePointerMove(), Is.Null);
        }

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = Somebody(level, "character_boots", Nature.Character, 64f);
                ring = Somebody(level, "ring", Nature.Pickup, 8f, "message", "Old Ring", "sequence", "1:7");
                ring.PutAt(new Vector3(200f, 0f, 1f / 32f), Vector3.Zero);
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        // The words are given one behind the other, each with what it says.
        private static Entity Somebody(
            Level level, string name, Nature nature, float height, params string[] words)
        {
            var all = new Dictionary<string, string> { ["classname"] = name };
            for (int at = 0; at < words.Length; at += 2)
            {
                all[words[at]] = words[at + 1];
            }

            var lowest = new Vector3(-8f, -8f, 0f);
            var highest = new Vector3(8f, 8f, height);
            Entity made = level.Add(
                all, new EntityKind(name, nature, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
            made.PutAt(new Vector3(0f, 0f, 1f / 32f), Vector3.Zero);
            made.Lowest = lowest;
            made.Highest = highest;
            made.Stops = Stops.Box;
            return made;
        }
    }
}

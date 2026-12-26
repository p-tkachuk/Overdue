using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The party in the whole game: its people walk behind the leader, a dialog has another one lead, and he is the one
    /// whom the keys move and who is seen, in this level and in the next.
    /// </summary>
    public sealed class GamePartyTests
    {
        private const float FRAME = 0.05f;
        private const string KEY = "w";
        private static readonly string[] PEOPLE = { "Boots", "Rho" };

        private Parts parts;
        private Game game;

        private Party Party => game.Story.Party;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Set("begun", 1))
                .Switch("1:2", Command.Line("set_party_leader rho"))
                .Bytes();
            var map = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }",
            };
            files.All["maps/hall.bsp"] = map.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(PEOPLE.Select(name =>
                MadeUpTable.Line(
                    "character_" + name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
            parts = MadeUpParts.Of(files, _ => { });
            parts.Keys.Bind(KEY, "+forward");
            game = new Game(parts, null);
            var story = new Story();
            foreach (string name in PEOPLE)
            {
                story.Party.Members.Add(new Member(name));
            }

            story.Party.Leader = story.Party.Members[0];
            game.Begin(story);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void TheOtherStandsBehindTheLeaderFromTheBeginning()
        {
            EnterRoom();
            Entity rho = game.Level.Companions[0];

            Assert.That(rho.Words["classname"], Is.EqualTo("character_rho").IgnoreCase);
            Assert.That(rho.Walk.Follows, Is.SameAs(game.Level.Leader));
            Assert.That(Vector3.Distance(rho.Place, game.Level.Leader.Place), Is.InRange(20f, 200f));
        }

        [Test]
        public void AnotherOneLeadsAndIsMovedByTheKeys()
        {
            EnterRoom();
            Entity boots = game.Level.Leader, rho = game.Level.Companions[0];

            SayThatRhoLeads();
            Vector3 before = rho.Place;
            Pass(1f, new KeyChange(KEY, true));

            Assert.That(game.Level.Leader, Is.SameAs(rho));
            Assert.That(Party.Leader.Name, Is.EqualTo("Rho"));
            Assert.That(Vector3.Distance(before, rho.Place), Is.GreaterThan(30f));
            Assert.That(boots.Walk.Follows, Is.SameAs(rho));
            Assert.That(game.Story.Variables.Number("rho_in_party"), Is.EqualTo(1));
        }

        [Test]
        public void WhoLeadsAsTheLevelIsLeftComesIntoTheNextOne()
        {
            EnterRoom();
            SayThatRhoLeads();

            game.EnterMap("hall");
            Wait();

            Assert.That(game.Level.Leader.Words["classname"], Is.EqualTo("character_rho").IgnoreCase);
            Assert.That(game.Level.Companions.Count(one => one != null), Is.EqualTo(1));
        }

        private void SayThatRhoLeads()
        {
            parts.Console.Add("invoke 1:2");
            Pass(0.2f);
        }

        private void EnterRoom()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Space = new Spaces().Enter(level);
                level.Leader = parts.Levels.Make(
                    level, new Dictionary<string, string> { ["classname"] = "character_boots" },
                    new Vector3(0f, 0f, 0.05f), Vector3.Zero);
                return level;
            });
            Wait();
        }

        private void Wait()
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        // The keys go down and up in the first frame.
        private void Pass(float seconds, params KeyChange[] keys)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME, passed == 0f ? keys : null));
            }
        }
    }
}

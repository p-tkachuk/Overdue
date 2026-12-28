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
    /// <summary>Going on with the save of a story alone, in the whole game.</summary>
    public sealed class StoryAlonePlayTests
    {
        private static readonly string[] PEOPLE = { "Boots", "Rho", "Paco" };

        private MadeUpFiles files;
        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Set("begun", 1)).Bytes();
            files.All["maps/hall.bsp"] = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }",
            }.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(PEOPLE.Select(name =>
                MadeUpTable.Line(
                    "character_" + name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [TestCase(false)]
        [TestCase(true)]
        public void ASplitPartyIsOneAgainInTheNextLevel(bool isLoaded)
        {
            // The party 1, of Rho alone, is played, and that of Boots and Paco waits.
            var story = new Story { Played = 5000 };
            story.Variables.Set("crabs", 2);
            foreach (string name in PEOPLE)
            {
                (name == "Rho" ? story.Party.Members : story.Party.Others).Add(new Member(name));
            }

            story.Party.Leader = story.Party.Members[0];
            story.Party.Number = 1;
            var waiting = new WaitingParty(0) { Leader = "Boots", Place = Vector3.One };
            waiting.Members.Add("Boots");
            waiting.Members.Add("Paco");
            story.Party.Waiting.Add(waiting);
            game.Begin(story);
            EnterRoom();
            Assert.That(game.Story.Party.Number, Is.EqualTo(1));

            if (isLoaded)
            {
                files.All["save/zoe/newsave00000001.sav"] = game.Saves.Write(
                    game.Story, game.Level, "a|b", "map hall", new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                Assert.That(game.Flow.Load("zoe/newsave00000001"), Is.True);
            }
            else
            {
                game.Flow.Go("hall", null);
            }

            game.Frame(new FrameInput(0f));
            Wait();

            Assert.That(game.Level.Map.Name, Is.EqualTo("hall"));
            Assert.That(ReferenceEquals(game.Story, story), Is.EqualTo(!isLoaded));
            Assert.That(game.Story.Variables.Number("crabs"), Is.EqualTo(2f));
            Party party = game.Story.Party;
            Assert.That((party.Number, string.Join(",", party.Members.Select(one => one.Name)), party.Waiting.Count),
                Is.EqualTo((0, "Boots,Paco", 0)));
        }

        private void EnterRoom()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Space = new Spaces().Enter(level);
                level.Leader = parts.Levels.Make(
                    level, new Dictionary<string, string> { ["classname"] = "character_rho" },
                    new Vector3(0f, 0f, 0.05f), Vector3.Zero);
                return level;
            }, isNew: false);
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
    }
}

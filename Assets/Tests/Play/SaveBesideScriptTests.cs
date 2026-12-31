using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The game is saved while a script beside it moves what it has made, such as cars that fly past.</summary>
    public sealed class SaveBesideScriptTests
    {
        private const float FRAME = 0.05f;
        private const int SHEET = 256;

        private static readonly Vector3 FROM = new Vector3(-200f, 0f, 100f), TO = new Vector3(200f, 0f, 100f);

        private Parts parts;
        private Game game;

        private Entity[] Cars => game.Level.Entities.Where(one => one.Kind?.Name == "car").ToArray();

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Line("loopambient traffic 0 0")).Bytes();
            files.All["scripts/traffic.s"] = new ScriptText()
                .Walks(1, FROM, TO, 5f).Orders(1, (0f, "newent=car")).Lasts(5f).ToBytes();
            files.All["maps/room.bsp"] = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" \"sequence\" \"1:1\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }",
            }.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(
                new[] { "character_boots", "car" }.Select(name => MadeUpTable.Line(
                    name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
            files.All["graphics/fonts/prochars.pcx"] =
                MadeUpPictures.Pcx(SHEET, SHEET, new byte[SHEET * SHEET], new byte[768]);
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
        public void ItsCarsAreNotThereTwiceAfterALoad()
        {
            game.EnterMap("room");
            Wait();
            for (int save = 0; save < 3; save++)
            {
                Pass(1f);
                Assert.That(Cars, Has.Length.EqualTo(1));
                Vector3 before = Cars[0].Place;
                Pass(0.5f);
                Assert.That(Cars[0].Place.X, Is.GreaterThan(before.X), "It goes on its way.");

                game.Continue(game.Saves.Read(game.Saves.Write(game.Story, game.Level, string.Empty)));
                Wait();
            }

            Assert.That(game.Level.AmbientScenes, Is.EqualTo(new[] { "traffic" }));
            Assert.That(Cars, Has.Length.EqualTo(1));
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

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }
    }
}

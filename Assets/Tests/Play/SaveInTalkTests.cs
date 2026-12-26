using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The game is saved while two talk, and goes on in the midst of their talk.</summary>
    public sealed class SaveInTalkTests
    {
        private const float FRAME = 0.05f;
        private const int SHEET = 256;

        private static readonly Vector2 INSIDE = new Vector2(320f, 80f);

        private Parts parts;
        private Game game;

        private Entity Clerk => game.Level.Entities.Single(
            one => one.Words != null && one.Words.TryGetValue("targetname", out string name) && name == "clerk");

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Window("1:5", Record.Talk(string.Empty, string.Empty, "clerk", "PlayerChar0", 1, 1))
                .Switch("1:2", Command.Line("SetCollisionCallback crab hero 1:3"), Command.Goto("1:5"))
                .Bytes();
            files.All["maps/room.bsp"] = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }"
                    + "{ \"classname\" \"character_clerk\" \"targetname\" \"clerk\" \"origin\" \"8 116 24\" }",
            }.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(
                new[] { "Boots", "Clerk" }.Select(name => MadeUpTable.Line(
                    "character_" + name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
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
        public void TheTalkGoesOnAndEndsWithItsWindow()
        {
            game.EnterMap("room");
            Wait();
            parts.Console.Add("invoke 1:2");
            Pass(1f);
            Assert.That(Clerk.Talk.IsTalking);
            Entity before = Clerk;

            game.Continue(game.Saves.Read(game.Saves.Write(game.Story, game.Level, string.Empty)));
            Wait();
            Pass(0.3f);

            Assert.That(Clerk, Is.Not.SameAs(before));
            Assert.That((Clerk.Talk.IsTalking, Clerk.Talk.With), Is.EqualTo((true, game.Level.Leader)));
            Assert.That(Clerk.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(game.Story.Pairs.Select(pair => (pair.First, pair.Second, pair.Entry)),
                Is.EqualTo(new[] { ("crab", "hero", "1:3") }));

            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE));

            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(Clerk.Talk.IsTalking, Is.False);
            Pass(6f);
            Assert.That(Clerk.Talk, Is.Null);
            Assert.That(Clerk.Angles.Y, Is.EqualTo(Clerk.HomeYaw).Within(1f));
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

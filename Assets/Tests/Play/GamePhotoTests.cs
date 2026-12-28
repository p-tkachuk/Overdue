using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The photo camera in the whole game, from its key to the dialog that asks for a photograph.</summary>
    public sealed class GamePhotoTests
    {
        private const float FRAME = 0.05f;
        private const string FORWARD = "w";

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Line("photo_findentity found sequence 1:7"))
                .Switch("1:2", Command.Line("checkgamestate free"))
                .Bytes();
            files.All["configs/photo.cfg"] = GameText.ENCODING.GetBytes("caminit firstperson");
            files.All["configs/anox.cfg"] = GameText.ENCODING.GetBytes("caminit anox");
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, new OneView());
            parts.Keys.Bind("F11", "photo_toggle");
            parts.Keys.Choose("+forward", new[] { FORWARD });
            var story = new Story();
            story.Party.Members.Add(new Member("Boots"));
            story.Party.Leader = story.Party.Members[0];
            game.Begin(story);
            Enter();
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ADialogFindsWhomThePlayerHasPhotographed()
        {
            Assert.That(Found(), Is.EqualTo(0));

            Tap("F11");
            Pass(2);
            Tap("SPACE");
            Pass(4);

            Photograph taken = game.Story.Photographs[0];
            Assert.That(taken.Seen.Select(one => one.Sequence), Is.EqualTo(new[] { "1:7" }));
            Assert.That(game.Shown.Cutouts.Select(one => one.Picture), Has.Member(taken.Picture));
            Assert.That(Found(), Is.EqualTo(1));

            Tap("ESCAPE");
            Pass(2);
            Assert.That(game.Shown.Cutouts.Select(one => one.Picture), Has.No.Member(taken.Picture));
        }

        [Test]
        public void TheLeaderStandsStillAndIsNotFreeWhileTheCameraIsOut()
        {
            Vector3 place = game.Level.Leader.Place;
            Tap("F11");
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(FORWARD, true) }));
            Pass(10);
            Assert.That(game.Level.Leader.Place, Is.EqualTo(place));
            Assert.That(game.Shown.Eye.FieldOfView, Is.LessThan(90f));
            Assert.That(Free(), Is.EqualTo(0));

            Tap("F1");
            Pass(2);
            Assert.That((Free(), game.Shown.Eye.FieldOfView), Is.EqualTo((1.0, 90f)));
        }

        private double Found()
        {
            game.Story.Variables.Set("found", 9);
            parts.Console.Add("invoke 1:1");
            Pass(2);
            return game.Story.Variables.Number("found");
        }

        private double Free()
        {
            game.Story.Variables.Set("free", 9);
            parts.Console.Add("invoke 1:2");
            Pass(2);
            return game.Story.Variables.Number("free");
        }

        private void Tap(string key) =>
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange(key, true), new KeyChange(key, false) }));

        private void Pass(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
                level.Leader = Somebody(level, "character_boots", new Vector3(0f, 0f, 1f / 32f));
                Entity guard = Somebody(level, "guard", new Vector3(200f, 0f, 1f / 32f), "sequence", "1:7");
                guard.Look.Model = "models/guard/guard.mda";
                Somebody(level, "behind", new Vector3(-200f, 0f, 1f / 32f)).Look.Model = "models/guard/guard.mda";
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

        private static Entity Somebody(Level level, string name, Vector3 place, params string[] words)
        {
            var all = new Dictionary<string, string> { ["classname"] = name };
            for (int at = 0; at < words.Length; at += 2)
            {
                all[words[at]] = words[at + 1];
            }

            var lowest = new Vector3(-8f, -8f, 0f);
            var highest = new Vector3(8f, 8f, 64f);
            Entity made = level.Add(
                all, new EntityKind(name, Nature.Character, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
            made.PutAt(place, Vector3.Zero);
            made.Lowest = lowest;
            made.Highest = highest;
            made.Stops = Stops.Box;
            return made;
        }

        private sealed class OneView : ILevelView
        {
            public bool Prepare(Level level, float milliseconds) => true;

            public void Show(Shown shown, float share)
            {
            }

            public Picture Photograph(int width, int height) =>
                new Picture(width, height, new byte[width * height * Picture.PIXEL_SIZE], false);

            public void Drop()
            {
            }
        }
    }
}

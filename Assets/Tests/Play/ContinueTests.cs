using System;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Play;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Going on with a save, with the parts that read it and its map.</summary>
    public sealed class ContinueTests
    {
        private const string THINGS =
            "{ \"classname\" \"worldspawn\" }{ \"classname\" \"path_corner\" \"origin\" \"8 16 24\" }";

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            var map = new MadeUpMap { Things = THINGS };
            files.All["maps/room.bsp"] = map.ToFile();
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void TheStoryAndTheLevelGoOnFromTheSave()
        {
            Continue(Save(0));

            Assert.That(game.Level.Map.Name, Is.EqualTo("room"));
            Assert.That(game.Level.Ticks, Is.EqualTo(500));
            Assert.That(game.Level.Find(2).Place, Is.EqualTo(new Vector3(8f, 16f, 25f)));
            Assert.That(game.Level.Leader, Is.SameAs(game.Level.Find(1)));
            Assert.That(game.Story.Played, Is.EqualTo(90500));
            game.Frame(new FrameInput(0.15f));
            Assert.That(game.Level.Ticks, Is.EqualTo(501));
        }

        [Test]
        public void ASaveOfAnotherMapLeavesNoLevel()
        {
            ISave save = Save(1);
            Assert.That(() => Continue(save), Throws.TypeOf<InvalidDataException>());
            Assert.That(game.Level, Is.Null);
            Assert.That(game.IsLoading, Is.False);
            Continue(Save(0));
            Assert.That(game.Level, Is.Not.Null);
        }

        /// <param name="wrong">How much the number of its map is wrong.</param>
        private ISave Save(int wrong)
        {
            WrittenSave save = new WrittenSave(new SavedMap()) { MapName = "room" }.With(
                new WrittenEntity(2, "path_corner").At(8f, 16f, 25f));
            save.Checksum = WrittenSave.ChecksumOf(parts.Maps.Read("room").ThingsText) + wrong;
            return game.Saves.Read(save.File());
        }

        private void Continue(ISave save)
        {
            game.Continue(save);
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

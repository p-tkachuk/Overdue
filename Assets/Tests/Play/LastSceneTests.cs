using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The program ends while the save of a scene is still being written behind the game.</summary>
    public sealed class LastSceneTests
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "overdue-last-" + Guid.NewGuid());

        private Parts parts;
        private Game game;

        private string Saves => Path.Combine(folder, "save", "global");

        [SetUp]
        public void EnterALevel()
        {
            parts = new Parts(new MadeUpFiles(), new MadeUpTables(), folder, line => { });
            game = new Game(parts, null);
            game.Begin(new Story());
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
                level.Space = new Spaces().Enter(level);
                return level;
            });
            for (Stopwatch waited = Stopwatch.StartNew(); game.IsLoading; Thread.Sleep(1))
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0.05f));
            }
        }

        [TearDown]
        public void DeleteFolder() => Directory.Delete(folder, true);

        [Test]
        public void ItsSaveIsWholeWhenTheProgramEnds()
        {
            // Another program has the first file open, so for a quarter of a second nothing gets further.
            Directory.CreateDirectory(Saves);
            string held = Path.Combine(Saves, "anoxsave4.sav");
            File.WriteAllBytes(held, new byte[] { 1 });
            using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                game.Flow.Note(4, "Held up", "a");
                game.Flow.Note(5, "Last", "b");
                game.Leave();
                game.Flow.AwaitFiles();
                parts.Dispose();
                Assert.That(
                    Directory.GetFiles(Saves).Select(Path.GetFileName),
                    Is.EquivalentTo(new[] { "anoxcin.lst", "anoxsave4.sav", "anoxsave5.sav" }));
            }

            byte[] save = File.ReadAllBytes(Path.Combine(Saves, "anoxsave5.sav"));
            Assert.That(game.Saves.Read(save).MapName, Is.EqualTo("room"));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What is heard in the whole game, with the part that reads the files of sounds.</summary>
    public sealed class GameSoundTests
    {
        private const string HUM = "sound/drip.wav";
        private const float FRAME = 1f / 64f;

        private readonly List<string> logged = new List<string>();

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All[HUM] = Wave(1000, 4000);
            logged.Clear();
            parts = MadeUpParts.Of(files, logged.Add);
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ALevelIsHeardFromWhereItIsSeen()
        {
            Enter();
            Run(0.5f);

            HeardSound hum = game.Heard.Sounds.Single();
            Assert.That(hum.Sound.Name, Is.EqualTo(HUM));
            Assert.That(hum.At, Is.EqualTo(0.5f).Within(2f * FRAME));
            Assert.That(game.Heard.Ear.Place, Is.EqualTo(game.Shown.Eye.Place));
            Assert.That(game.Heard.Ear.Place, Is.Not.EqualTo(Vector3.Zero));

            game.Leave();
            game.Frame(new FrameInput(FRAME));
            Assert.That(game.Heard.Sounds, Is.Empty);
        }

        [Test]
        public void InAMenuItStandsStill()
        {
            Enter();
            Run(0.5f);
            game.Holds.Take(Holder.Menu, Things.Time);
            float at = game.Heard.Sounds.Single().At;
            Run(0.5f);

            Assert.That(game.Heard.Sounds.Single().Rate, Is.Zero);
            Assert.That(game.Heard.Sounds.Single().At, Is.EqualTo(at));

            game.Holds.LetGo(Holder.Menu, Things.Time);
            Run(0.5f);
            Assert.That(game.Heard.Sounds.Single().At, Is.GreaterThan(at));
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("cellar"));
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Add(new Dictionary<string, string>()).Hum = "drip";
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

        private void Run(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        // Silence with 16 bits a sample.
        private static byte[] Wave(int rate, int samples)
        {
            var file = new MemoryStream();
            var writer = new BinaryWriter(file, Encoding.ASCII);
            int bytes = samples * sizeof(short);
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + bytes);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * sizeof(short));
            writer.Write((short)sizeof(short));
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(bytes);
            writer.Write(new byte[bytes]);
            return file.ToArray();
        }
    }
}

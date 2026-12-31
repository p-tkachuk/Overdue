using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is heard in the whole game, with the part that reads the files of sounds.</summary>
    public sealed class GameSoundTests
    {
        private const string HUM = "sound/drip.wav";
        private const string SONG = "music/waves.wav";
        private const float FRAME = 1f / 64f;

        private readonly List<string> logged = new List<string>();

        private Parts parts;
        private Game game;
        private CountingOutput output;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All[HUM] = Wave(1000, 4000);
            files.All[SONG] = Wave(1000, 60000);
            files.All["gameflow/den.ape"] = new DialogFile()
                .Switch("1:1", Command.Line("playsound drip 1 1 1"))
                .Bytes();
            logged.Clear();
            parts = MadeUpParts.Of(files, logged.Add);
            output = new CountingOutput();
            game = new Game(parts, null, output: output);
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
        public void InAPauseAllSoundStandsStillWithTheMusicToo()
        {
            Enter(SONG);
            Run(0.5f);
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("F10", true) }));
            Assert.That(game.Heard.Sounds, Has.Count.EqualTo(2));
            game.Frame(new FrameInput(FRAME));
            float[] before = game.Heard.Sounds.Select(one => one.At).ToArray();
            Run(0.5f);
            Assert.That(game.Heard.Sounds.Select(one => one.At), Is.EqualTo(before));
            Assert.That(game.Heard.Sounds.All(one => one.Rate == 0f));

            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("F10", false), new KeyChange("F10", true) }));
            Run(0.5f);
            Assert.That(game.Heard.Sounds.All(one => one.Rate > 0f));
            Assert.That(game.Heard.Sounds[0].At, Is.EqualTo(before[0] + 0.5f).Within(3f * FRAME));
        }

        [Test]
        public void WhatIsHeardIsPlayedInEveryFrame()
        {
            game.Frame(new FrameInput(FRAME));
            Assert.That(output.Played, Is.EqualTo(new[] { 0 }), "also without a level");

            Enter();
            Run(0.5f);
            Assert.That(output.Played.Last(), Is.EqualTo(1));
            Assert.That(output.Heard, Is.SameAs(game.Heard));
            int before = output.Drops;
            game.Leave();
            Assert.That(output.Drops, Is.EqualTo(before + 1));
            game.Frame(new FrameInput(FRAME));
            Assert.That(output.Played.Last(), Is.Zero);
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

        [Test]
        public void MusicGoesOnFromLevelToLevel()
        {
            Enter(SONG);
            Run(3f);
            HeardSound song = game.Heard.Sounds.Single(one => one.Sound.Name == SONG);
            Assert.That(song.Loudness, Is.GreaterThan(0f));
            Enter();
            Run(0.5f);
            Assert.That(game.Level.Music, Is.EqualTo(SONG));
            Assert.That(game.Heard.Sounds.Single(one => one.Sound.Name == SONG).At, Is.GreaterThan(3.4f));
        }

        [Test]
        public void ALineOfADialogIsHeard()
        {
            Enter();
            parts.DialogCommands.Run(new Words("playsound", "drip"));
            Run(0.1f);
            Assert.That(game.Heard.Sounds.Count(one => one.Sound.Name == HUM), Is.EqualTo(2));
        }

        // While it comes in, the eye is still where it was in the level before.
        [Test]
        public void WhatTheFirstEntryOfALevelHasSomebodySayIsHeardHoweverFarTheLastLevelWasSeenFrom()
        {
            game.Begin(new Story());
            Enter();
            Run(0.1f);
            var far = new Vector3(9000f, 0f, 0f);
            Enter(() =>
            {
                var level = new Level(new EmptyMap("den"));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = level.Add(1, new Dictionary<string, string>());
                level.Leader.PutAt(far, Vector3.Zero);
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Run(0.1f);

            Assert.That(Vector3.Distance(game.Heard.Ear.Place, far), Is.LessThan(1000f));
            Assert.That(game.Heard.Sounds.Count(one => one.Sound.Name == HUM), Is.EqualTo(1));
        }

        private void Enter(string music = null) => Enter(() =>
        {
            var level = new Level(new EmptyMap("cellar")) { Music = music };
            level.Leader = level.Add(new Dictionary<string, string>());
            level.Add(new Dictionary<string, string>()).Hum = "drip";
            level.Space = new Spaces().Enter(level);
            return level;
        });

        private void Enter(Func<Level> make)
        {
            game.Enter(make);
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

        private sealed class CountingOutput : ISoundOutput
        {
            /// <summary>How many sounds there were in each frame.</summary>
            public List<int> Played { get; } = new List<int>();

            public Heard Heard { get; private set; }

            public int Drops { get; private set; }

            public void Play(Heard heard)
            {
                Heard = heard;
                Played.Add(heard.Sounds.Count);
            }

            public void Drop() => Drops++;
        }

        private sealed class Words : ICall
        {
            private readonly string[] arguments;

            public Words(string name, params string[] arguments)
            {
                Name = name;
                this.arguments = arguments;
            }

            public string Name { get; }

            public int Count => arguments.Length;

            public string Text(int index) => arguments[index];

            public double Number(int index) => 0;

            public void Answer(int index, double value) => throw new InvalidOperationException();

            public string Rest => throw new InvalidOperationException();

            public string Word(int index) => throw new InvalidOperationException();

            public void Answer(int index, string text) => throw new InvalidOperationException();
        }

        // Silence with 16 bits a sample.
        internal static byte[] Wave(int rate, int samples)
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

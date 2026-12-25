using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;

namespace Overdue.Tests
{
    /// <summary>What floats in a level of the whole game, with the part that lets it fly.</summary>
    public sealed class GameParticleTests
    {
        private const float FRAME = 1f / 64f;

        // 50 a second, each for half a second: 25 at once.
        private const string SCRIPT =
            "APD1\ngenerator : a\ngentexture : puffs/one.tga\nflow : 1000 : 0 : 50\nalpha : 500 : 0 : 255\n";

        private readonly List<string> logged = new List<string>();

        private MadeUpFiles files;
        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            files.All["particles/puff.apd"] = Encoding.ASCII.GetBytes(SCRIPT);
            files.All["puffs/one.tga"] = MadeUpPictures.Tga(2, 1, 1, 24, 1, 2, 3);
            logged.Clear();
            parts = MadeUpParts.Of(files, logged.Add);
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void WhatStreamsIsSeenInEachFrameOnce()
        {
            Enter();
            Run(2f);
            int before = game.Shown.Patches.Count;
            Assert.That(before, Is.EqualTo(25).Within(1));
            game.Holds.Take(Holder.Menu, Things.Time);
            Run(1f);
            Assert.That(game.Shown.Patches.Count, Is.EqualTo(before), "In a menu it stands still, and is seen.");
            Assert.That(logged.Where(line => line.Contains("puff")), Is.Empty);
        }

        [Test]
        public void WithTheLevelItIsGone()
        {
            Enter();
            Run(2f);
            Assert.That(game.Shown.Patches, Is.Not.Empty);
            game.Leave();
            Assert.That(game.Shown.Patches, Is.Empty);
            game.Frame(new FrameInput(FRAME));
            Assert.That(game.Shown.Patches, Is.Empty);
        }

        [Test]
        public void ItIsReadBeforeTheLevelBegins()
        {
            Enter();
            game.Frame(new FrameInput(FRAME));
            files.All.Clear();
            Run(2f);
            Assert.That(game.Shown.Patches, Is.Not.Empty);
            Assert.That(logged.Where(line => line.Contains("puff")), Is.Empty);
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("cellar"));
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Add(new Dictionary<string, string> { ["npsimple"] = "puff" });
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
    }
}

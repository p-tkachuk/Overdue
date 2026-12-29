using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Play;
using Overdue.Saves;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The music that plays when the player goes on with a save.</summary>
    public sealed class MusicOfSaveTests
    {
        private const string SONG = "music/waves.wav", OTHER = "music/wind.wav";
        private const float FRAME = 1f / 64f;

        // Longer than music takes to go.
        private const float LATER = 3f;

        private readonly Choices choices = new Choices();

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All[SONG] = files.All[OTHER] = GameSoundTests.Wave(1000, 60000);
            files.All["maps/cellar.bsp"] = new MadeUpMap().ToFile();
            parts = MadeUpParts.Of(files, _ => { }, choices: choices);
            game = new Game(parts, null);
            game.Enter(() => NewLevel(new EmptyMap("cellar"), SONG));
            Run(LATER);
            Assert.That(Heard(), Is.EqualTo(new[] { SONG }));
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [TestCase(false, SONG)]
        [TestCase(true)]
        public void ThatOfBeforeGoesWhenTheSaveHasNone(bool playsWhole, params string[] expected)
        {
            choices.PlaysWholeCinematics = playsWhole;
            game.Continue(Save(null));
            Run(LATER);

            Assert.That(Heard(), Is.EqualTo(expected));
            Assert.That(game.Level.Music, Is.EqualTo(expected.SingleOrDefault()));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThatOfTheSavePlays(bool playsWhole)
        {
            choices.PlaysWholeCinematics = playsWhole;
            game.Continue(Save(OTHER));
            Run(LATER);

            Assert.That(Heard(), Is.EqualTo(new[] { OTHER }));
        }

        [Test]
        public void FromMapToMapItGoesOnAlsoBehindASave()
        {
            choices.PlaysWholeCinematics = true;
            game.Continue(Save(OTHER));
            Run(LATER);
            game.Enter(() => NewLevel(new EmptyMap("cellar"), null));
            Run(LATER);

            Assert.That(Heard(), Is.EqualTo(new[] { OTHER }));
        }

        private static Level NewLevel(IMap map, string music)
        {
            var level = new Level(map) { Music = music, Weather = new Weather() };
            level.Leader = level.Add(new Dictionary<string, string>());
            level.Space = new Spaces().Enter(level);
            return level;
        }

        private string[] Heard() => game.Heard.Sounds.Select(one => one.Sound.Name).ToArray();

        private void Run(float seconds)
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }

            for (float past = 0f; past < seconds; past += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private static ISave Save(string music) => new MadeSave("cellar", map => NewLevel(map, music));
    }

    /// <summary>A save with a level in it.</summary>
    internal sealed class MadeSave : ISave
    {
        private readonly Func<IMap, Level> level;
        private readonly Story story;

        /// <param name="story">Null for an empty one.</param>
        public MadeSave(string mapName, Func<IMap, Level> level, Story story = null)
        {
            MapName = mapName;
            this.level = level;
            this.story = story ?? new Story();
        }

        public string MapName { get; }

        public string Line => null;

        public DateTime? Written => null;

        public string Comment => string.Empty;

        public long Played => 0;

        public IReadOnlyList<IReadOnlyList<string>> Keys => new string[0][];

        public Story Story() => story;

        public Level Level(IMap map) => level(map);
    }
}

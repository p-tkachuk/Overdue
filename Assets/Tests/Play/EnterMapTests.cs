using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Entering a map's file by its name, with the parts that read it.</summary>
    public sealed class EnterMapTests
    {
        private const string WALL = "textures/wall";
        private const string SKY = "graphics/sky/dusk";

        private readonly ConcurrentQueue<string> log = new ConcurrentQueue<string>();
        private MadeUpFiles files;
        private Parts parts;
        private Game game;

        // Steps are asked for in every level, and here nobody has recorded any.
        private IEnumerable<string> LogButSteps => log.Where(
            line => !line.Contains("footsteps") && !line.Contains("conchars"));

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            byte[] picture = MadeUpPictures.Tga(2, 1, 1, 24, 10, 20, 30);
            files.All[WALL + ".tga"] = picture;
            foreach (string side in new[] { "rt", "bk", "lf", "dn", "up", "ft" })
            {
                files.All[SKY + side + ".tga"] = picture;
            }

            var map = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" \"sky\" \"dusk\" \"fog\" \"0.5 1 0 0\" }"
                    + "{ \"classname\" \"path_corner\" \"origin\" \"8 16 24\" }",
                Light = new byte[75],
            };
            map.AddFace(map.AddFinish("wall"), MadeUpMap.Floor(0, 0, 64, 64), new byte[] { 0 }, 0);
            files.All["maps/room.bsp"] = map.ToFile();
            files.All["maps/broken.bsp"] = new byte[] { 1, 2, 3 };
            log.Clear();
            parts = MadeUpParts.Of(files, log.Enqueue);
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItsPicturesAreReadBeforeItIsThere()
        {
            game.EnterMap("Room");
            Assert.That(game.IsLoading);
            FinishLoading();

            Assert.That(game.Level.Map.Faces.Single().Surface.Pictures.Single(), Is.EqualTo(WALL).IgnoreCase);
            Assert.That(parts.Pictures.Get(WALL), Is.Not.Null);
            Assert.That(LogButSteps, Is.Empty, "Nobody had to wait for a picture of the level.");
        }

        [Test]
        public void WhatTheMapWritesIsInTheLevelAndCanBeBumpedInto()
        {
            game.EnterMap("room");
            FinishLoading();

            Assert.That(game.Level.Entities.Last().Place, Is.EqualTo(new Vector3(8, 16, 24)));
            Assert.That(game.Level.Space, Is.Not.Null);
            Assert.That(game.Level.Leader, Is.Null, "It is only looked at.");
        }

        [Test]
        public void WhatIsGoneInTheStoryDoesNotComeBack()
        {
            var story = new Story();
            story.Gone.All.Add(new GoneThings(Gone.NumberOf("room"), new Vector3(8, 16, 24)));
            game.Begin(story);
            game.EnterMap("room");
            FinishLoading();

            Assert.That(game.Level.Entities.Select(entity => entity.Number), Is.EqualTo(new[] { 0 }));
        }

        [TestCase(false, "Room", 2)]
        [TestCase(true, "room", 1)]
        public void WithQuestsMendedAMapHasOneSpellingByWhateverWayOneComesIn(bool isMended, string name, int later)
        {
            parts.Choices.MendsQuests = isMended;
            game.Begin(StoryWithRoomTaken());
            game.EnterMap("Room");
            FinishLoading();
            Assert.That((game.Level.Map.Name, game.Level.Entities.Count()), Is.EqualTo((name, 1)));

            game.EnterMap("room");
            FinishLoading();
            Assert.That(game.Level.Entities.Count(), Is.EqualTo(later));
        }

        [TestCase(false, "Room", 2)]
        [TestCase(true, "room", 1)]
        public void SoHasTheMapOfASave(bool isMended, string name, int later)
        {
            parts.Choices.MendsQuests = isMended;
            game.Continue(new MadeSave("Room", LevelOf, StoryWithRoomTaken()));
            FinishLoading();
            Assert.That(game.Level.Map.Name, Is.EqualTo(name));

            game.EnterMap("room");
            FinishLoading();
            Assert.That(game.Level.Entities.Count(), Is.EqualTo(later));
        }

        [Test]
        public void ALevelWaitsForTheModelsThatWereAskedForAhead()
        {
            files.All["models/crate.md2"] = MadeUpModel.Triangle(
                new MadeUpFrame("stand_1", (0, 0, 0), (1, 0, 0), (0, 1, 0))).ToFile();
            files.All["models/coat.bmp"] = MadeUpPictures.Bmp(1, 1, null, 10, 20, 30);
            game.EnterMap("room");
            parts.Models.Ahead("models/crate.md2");
            FinishLoading();

            Assert.That(parts.Models.Get("models/crate.md2"), Is.Not.Null);
            Assert.That(LogButSteps, Is.Empty);
        }

        [Test]
        public void WhoeverIsInItMoves()
        {
            files.All["models/flag.md2"] = MadeUpModel.Triangle(
                new MadeUpFrame("amb_a1", (0, 0, 0), (1, 0, 0), (0, 1, 0)),
                new MadeUpFrame("amb_a2", (0, 0, 0), (1, 0, 0), (0, 1, 1)),
                new MadeUpFrame("wave_a1", (0, 0, 0), (1, 0, 0), (0, 1, 2)),
                new MadeUpFrame("wave_a2", (0, 0, 0), (1, 0, 0), (0, 1, 3))).ToFile();
            files.All["models/coat.bmp"] = MadeUpPictures.Bmp(1, 1, null, 10, 20, 30);
            game.EnterMap("room");
            FinishLoading();
            Entity flag = game.Level.Add(new Dictionary<string, string>());
            flag.Look.Model = "models/flag.md2";
            flag.Animation.Ask(new Act("wave_a", ActKind.Loop));

            Run(1.25f);

            Assert.That(flag.Look.Moment.Frame, Is.InRange(2, 3));
            Assert.That(flag.Look.Moment.Next, Is.EqualTo(5 - flag.Look.Moment.Frame));
        }

        [Test]
        public void LinesOfTheConsoleChangeItsSkyAndItsFog()
        {
            game.EnterMap("room");
            FinishLoading();
            Assert.That(game.Level.Weather.Sky.Pictures.First(), Does.StartWith(SKY).IgnoreCase);
            Assert.That(game.Level.Weather.Fog.Density, Is.EqualTo(0.5f).Within(0.0001));

            parts.Console.Add("sky night 5\ngl_fog 0.25 0 1 0 1000");
            game.Frame(new FrameInput(0f));
            Assert.That(game.Level.Weather.Sky.Pictures.First(), Does.Contain("night"));
            Assert.That(game.Level.Weather.Sky.DegreesPerSecond, Is.EqualTo(5f));
            Run(0.5f);
            Assert.That(game.Level.Weather.Fog.Density, Is.EqualTo(0.375f).Within(0.01), "On its way.");
            Run(1f);

            Assert.That(game.Level.Weather.Fog.Density, Is.EqualTo(0.25f).Within(0.0001));
            Assert.That(Vector3.Distance(game.Level.Weather.Fog.Color, Vector3.UnitY), Is.LessThan(0.0001f));
        }

        [Test]
        public void ALineThatNobodyCarriesOutIsToldOnce()
        {
            parts.Console.Add("shake_it 1\nshake_it 2\nsky night");
            game.Frame(new FrameInput(0.01f));

            Assert.That(log.Count(line => line.Contains("shake_it")), Is.EqualTo(1));
            Assert.That(log.Count(line => line.Contains("sky")), Is.EqualTo(0), "Without a level it does nothing.");
        }

        [TestCase("broken", typeof(InvalidDataException))]
        [TestCase("nowhere", typeof(FileNotFoundException))]
        public void AMapThatCannotBeReadIsToldAndLeavesNoLevel(string name, Type error)
        {
            game.EnterMap(name);

            Assert.That(FinishLoading, Throws.TypeOf(error));

            Assert.That((game.Level, game.IsLoading), Is.EqualTo((null as Levels.Level, false)));
            game.EnterMap("room");
            FinishLoading();
            Assert.That(game.Level.Map.Name, Is.EqualTo("room"));
        }

        // What stands in the room was taken by somebody who came in under a capital letter.
        private static Story StoryWithRoomTaken()
        {
            var story = new Story();
            story.Gone.All.Add(new GoneThings(Gone.NumberOf("Room"), new Vector3(8, 16, 24)));
            return story;
        }

        private static Level LevelOf(IMap map)
        {
            var level = new Level(map) { Weather = new Weather() };
            level.Leader = level.Add(new Dictionary<string, string>());
            level.Space = new Spaces().Enter(level);
            return level;
        }

        private void FinishLoading()
        {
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
            const float FRAME = 1f / 64f;
            for (float passed = 0f; passed < seconds; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }
    }
}

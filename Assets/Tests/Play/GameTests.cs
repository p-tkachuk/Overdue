using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The whole game without Unity, as far as its parts are written.</summary>
    public sealed class GameTests
    {
        private static readonly IReadOnlyDictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private ViewNotes view;
        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            view = new ViewNotes();
            parts = MadeUpParts.Of(new MadeUpFiles(), _ => { });
            game = new Game(parts, view, over: view);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void WithoutALevelTheFramesRunAndTheViewsAreAskedAllTheSame()
        {
            game.Frame(new FrameInput(0.05f));

            Assert.That(game.Clock.Now, Is.GreaterThan(0.0));
            Assert.That(game.Level, Is.Null);
            Assert.That(view.Notes, Is.EqualTo(new[] { "show", "show over it" }));
        }

        [Test]
        public void ALevelTicksWithTheClockAndStandsStillWhileTheTimeIsHeld()
        {
            Enter("one");
            Run(1f);
            long ticks = game.Level.Ticks;
            Assert.That(ticks, Is.InRange(9, 10));
            Assert.That(game.Level.Lights.Step, Is.EqualTo(ticks), "The lamps flicker with the ticks.");

            game.Holds.Take(Holder.Menu, Things.Time);
            Run(1f);

            Assert.That(game.Level.Ticks, Is.EqualTo(ticks));
        }

        [Test]
        public void ThePictureIsAsBrightAsThePlayerHasSetIt()
        {
            const string BRIGHTNESS = "u_gl_gamma";
            byte[] numbers = MadeUpProgram.Numbers();
            var brightness = new[] { 0.5f, 3f, 1.25f };
            Buffer.BlockCopy(
                brightness, 0, numbers, Array.IndexOf(SettingNames.ALL, BRIGHTNESS) * numbers.Length
                    / SettingNames.ALL.Length, brightness.Length * sizeof(float));
            var tables = new MadeUpTables();
            tables.All["SettingNumbers"] = numbers;
            parts.Dispose();
            parts = MadeUpParts.Of(new MadeUpFiles(), _ => { }, tables);
            game = new Game(parts, view, over: view);
            Enter("one");
            Assert.That(Shown(null), Is.EqualTo(1.25f), "The one it has at first.");
            Assert.That(Shown(2f), Is.EqualTo(2f));
            Assert.That(Shown(0f), Is.EqualTo(1.25f), "The slider does not go there.");
            Assert.That(Shown(9f), Is.EqualTo(1.25f), "Nor there.");

            float Shown(float? setting)
            {
                if (setting is float value)
                {
                    parts.Settings.Set(BRIGHTNESS, value);
                }

                Run(0.1f);
                return game.Shown.Gamma;
            }
        }

        // The second rule of the design: nothing of a level is left when it is entered again.
        [Test]
        public void OneLevelThenAnotherThenTheFirstAgain()
        {
            Story story = game.Story;
            Enter("one");
            Level first = game.Level;
            Run(0.5f);
            game.Holds.Take(Holder.Scene, Things.View);
            Enter("two");
            Assert.That(game.Level.Map.Name, Is.EqualTo("two"));
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));

            Enter("one");

            Assert.That(game.Level.Map.Name, Is.EqualTo("one"));
            Assert.That(game.Level, Is.Not.SameAs(first));
            Assert.That(game.Level.Ticks, Is.EqualTo(0));
            Assert.That(game.Story, Is.SameAs(story));
            Assert.That(view.Notes.Where(note => !note.StartsWith("show")), Is.EqualTo(
                new[] { "prepare one", "drop", "prepare two", "drop", "prepare one" }));
        }

        [Test]
        public void TheViewIsAskedAgainUntilItIsReadyAndNothingRunsMeanwhile()
        {
            view.FramesToPrepare = 3;
            Enter("one");

            Assert.That(view.Notes.Where(note => !note.StartsWith("show")), Is.EqualTo(
                new[] { "prepare one", "prepare one", "prepare one" }));
            Assert.That(view.Notes.Last(), Is.EqualTo("prepare one"), "Nobody has looked at it yet.");
            Assert.That(game.Level.Ticks, Is.EqualTo(0));
            game.Frame(new FrameInput(0.01f));
            Assert.That(view.Notes.Skip(view.Notes.Count - 2), Is.EqualTo(new[] { "show", "show over it" }));
        }

        [Test]
        public void ALevelThatCannotBeMadeIsToldAndLeavesNone()
        {
            game.Enter(() => throw new InvalidDataException("broken"));

            Assert.Throws<InvalidDataException>(FinishLoading);

            Assert.That((game.Level, game.IsLoading), Is.EqualTo(((Level)null, false)));
            Enter("one");
            Assert.That(game.Level, Is.Not.Null);
        }

        [Test]
        public void ANewStoryEndsTheLevel()
        {
            Enter("one");
            Story before = game.Story;

            game.Begin(new Story());

            Assert.That(game.Story, Is.Not.SameAs(before));
            Assert.That(game.Level, Is.Null);
        }

        private void Enter(string mapName)
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap(mapName));
                level.Leader = level.Add(NO_WORDS);
                level.Space = new Spaces().Enter(level);
                return level;
            });
            FinishLoading();
        }

        // The record is made on another thread, so how many frames it takes is not known.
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

        private sealed class ViewNotes : ILevelView, IInterfaceView
        {
            private int asked;

            public List<string> Notes { get; } = new List<string>();

            public int FramesToPrepare { get; set; } = 1;

            public bool Prepare(Level level, float milliseconds)
            {
                Notes.Add("prepare " + level.Map.Name);
                asked++;
                return asked >= FramesToPrepare;
            }

            public void Show(Shown shown, float share)
            {
                Assert.That(share, Is.InRange(0f, 1f));
                Notes.Add("show");
            }

            public void Show(Shown shown) => Notes.Add("show over it");

            public Picture Photograph(int width, int height) => throw new NotSupportedException();

            public void Drop()
            {
                asked = 0;
                Notes.Add("drop");
            }
        }
    }
}

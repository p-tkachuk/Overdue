using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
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
    /// <summary>What an open menu gets of a frame, and what the rest of the game does not get then.</summary>
    public sealed class GameMenuTests
    {
        private const string FORWARD = "W";
        private const float FRAME = 1f / 64f;

        // Inside the button for the subtitles on the page of the options.
        private static readonly Vector2 SUBTITLES = new Vector2(263f, 235f);

        private OneView view;
        private Parts parts;
        private Game game;

        private bool IsWalking => parts.Keys.Button("forward").IsHeld;

        private bool HasMenu => game.Holds.Of(Things.Keys) == Holder.Menu;

        [SetUp]
        public void MakeGame()
        {
            view = new OneView();
            var files = new MadeUpFiles();
            files.All["graphics/mouse_cursor.tga"] = MadeUpPictures.Tga(2, 1, 1, 24, 0, 0, 255);
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, view);
            parts.Keys.Bind(FORWARD, "+forward");
            game.Begin(new Story());
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("one"));
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                Assert.That(game.IsPointerAway, "A pointer is seen in the wait.");
                Frame();
                Thread.Sleep(1);
            }

            Frame();
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItHasTheKeysUntilItIsClosedAndTimeStandsStill()
        {
            OpenMenu();
            long ticks = game.Level.Ticks;
            Frame(Down(FORWARD), Up(FORWARD), Down(FORWARD));
            Assert.That(IsWalking, Is.False);
            Run(64);

            Assert.That(game.Level.Ticks, Is.EqualTo(ticks));

            CloseMenu();
            Frame(Up(FORWARD), Down(FORWARD));

            Assert.That(IsWalking);
        }

        [Test]
        public void AKeyThatGoesUpWhileItIsOpenIsLetGoOfAllTheSame()
        {
            Frame(Down(FORWARD));
            Assert.That(IsWalking);
            OpenMenu();
            Frame(Up(FORWARD));
            CloseMenu();

            Assert.That(IsWalking, Is.False);
        }

        [Test]
        public void ThePictureForASaveIsTakenOnceBehindTheOneThatIsSeen()
        {
            OpenMenu();
            Frame();

            int at = view.Notes.IndexOf("photograph 256 256");
            Assert.That(at, Is.GreaterThan(0));
            Assert.That(view.Notes.LastIndexOf("photograph 256 256"), Is.EqualTo(at));
            Assert.That(view.Notes[at - 1], Is.EqualTo("show"));
        }

        [Test]
        public void TheOptionsHaveTheirPageAndAClickSetsOne()
        {
            parts.Console.Add("mainmenu options");
            Run(64);
            parts.Settings.Set("u_subtitles", 0f);

            game.Frame(new FrameInput(FRAME, null, SUBTITLES));
            game.Frame(new FrameInput(FRAME, new[] { Down("MOUSE1") }, SUBTITLES, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, new[] { Up("MOUSE1") }, SUBTITLES));

            Assert.That(parts.Settings.Number("u_subtitles"), Is.Not.Zero);
        }

        [TestCase("goals")]
        [TestCase("equipment")]
        [TestCase("elementor")]
        [TestCase("collectables")]
        public void ThePagesOfTheStoryOpenByTheirCommands(string page)
        {
            game.Story.Variables.Set("KNOW_TO_COLLECT_TACOS", 1);
            parts.Console.Add("fatstat " + page);
            Run(64);

            Assert.That(HasMenu);
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);
        }

        [Test]
        public void ItsPointerIsSeenBesideTheScreen()
        {
            OpenMenu();
            game.Frame(new FrameInput(FRAME, pointerPlace: new Vector2(-50f, 100f)));

            Cutout last = game.Shown.Cutouts[game.Shown.Cutouts.Count - 1];
            Assert.That(last.First.Place, Is.EqualTo(new Vector2(-50f, 100f)));
            Assert.That(last.IsFree);
        }

        [Test]
        public void ANewLevelIsToldWhenNoMenuIsOpen()
        {
            var boots = new Member("Boots") { Level = 2, ToldLevel = 1 };
            OpenMenu();
            game.Story.Party.Members.Add(boots);
            Frame();
            Assert.That(boots.ToldLevel, Is.EqualTo(1));

            CloseMenu();
            Assert.That(boots.ToldLevel, Is.EqualTo(2));
        }

        [Test]
        public void AnotherStoryClosesIt()
        {
            OpenMenu();

            game.Begin(new Story());
            Frame();

            Assert.That(HasMenu, Is.False);
        }

        private static KeyChange Down(string key) => new KeyChange(key, true);

        private static KeyChange Up(string key) => new KeyChange(key, false);

        private void OpenMenu()
        {
            view.Notes.Clear();
            parts.Console.Add("mainmenu");
            Frame();
            Assert.That(HasMenu);
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);
        }

        // Escape goes out when the first page is there, and the menu closes when that one has gone.
        private void CloseMenu()
        {
            Run(64);
            Frame(Down("ESCAPE"), Up("ESCAPE"));
            Run(64);
            Assert.That(HasMenu, Is.False);
        }

        private void Run(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                Frame();
            }
        }

        private void Frame(params KeyChange[] keys) => game.Frame(new FrameInput(FRAME, keys));

        private sealed class OneView : ILevelView
        {
            public List<string> Notes { get; } = new List<string>();

            public bool Prepare(Level level, float milliseconds) => true;

            public void Show(Shown shown, float share) => Notes.Add("show");

            public Picture Photograph(int width, int height)
            {
                Notes.Add($"photograph {width} {height}");
                return new Picture(width, height, new byte[width * height * Picture.PIXEL_SIZE], false);
            }

            public void Drop()
            {
            }
        }
    }
}

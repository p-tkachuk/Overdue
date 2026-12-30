using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using Overdue.Pictures;
using Overdue.Play;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The pictures of windows and menus are read once, before anybody wants them, and stay.</summary>
    public sealed class UsualThingsTests
    {
        private readonly ConcurrentQueue<string> log = new ConcurrentQueue<string>();
        private MadeUpFiles files;
        private Parts parts;

        [SetUp]
        public void MakeParts()
        {
            log.Clear();
            files = new MadeUpFiles();
            parts = MadeUpParts.Of(files, log.Enqueue);
            foreach (string path in new[]
            {
                "graphics/interface/windows/frame.tga", "graphics/fonts/thin.tga", "gameflow/game/ox.tga",
                "textures/wall.tga",
            })
            {
                files.All[path] = parts.PictureFiles.Write(new Picture(1, 1, new byte[Picture.PIXEL_SIZE], false));
            }

            files.All["graphics/interface/broken.tga"] = new byte[1];
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void TheyAreThereUnderEveryNameAndNobodyWaits()
        {
            parts.ReadUsual();
            Assert.That(parts.Pictures.IsReady && parts.Sounds.IsReady, Is.True, "No level waits for them.");
            WaitFor("gameflow/game/ox.tga");
            Assert.That(parts.Pictures.IsRead("graphics/interface/windows/frame"), Is.True);
            Assert.That(parts.Pictures.Get("graphics/fonts/thin.pcx"), Is.Not.Null);
            Assert.That(parts.Pictures.Get("/gameflow/game/ox.tga"), Is.Not.Null);
            Assert.That(log, Is.Empty, "nor for one that nobody has asked for and that is broken");
        }

        [Test]
        public void WhatBelongsToALevelIsNotAmongThem()
        {
            parts.ReadUsual();
            WaitFor("gameflow/game/ox.tga");
            Assert.That(parts.Pictures.IsRead("textures/wall.tga"), Is.False);
        }

        [Test]
        public void WhatElseIsToBeDoneComesBehindThem()
        {
            bool isThere = false;
            using var done = new ManualResetEventSlim();
            parts.ReadUsual(() =>
            {
                isThere = parts.Pictures.IsRead("gameflow/game/ox.tga");
                done.Set();
            });
            Assert.That(done.Wait(TimeSpan.FromSeconds(10)), Is.True);
            Assert.That(isThere, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheUsualFontsAreTracedOnlyForThePlayerWhoHasChosenIt(bool hasChosen)
        {
            const string FONT = "graphics/fonts/prochars.pcx";
            const int SHEET = 256;
            files.All[FONT] = MadeUpPictures.Pcx(SHEET, SHEET, new byte[SHEET * SHEET], new byte[768]);
            using Parts chosen = MadeUpParts.Of(
                files, log.Enqueue, choices: new Choices { HasSmoothPictures = hasChosen });
            using var done = new ManualResetEventSlim();
            chosen.ReadUsual(done.Set);
            Assert.That(done.Wait(TimeSpan.FromSeconds(10)), Is.True);
            Assert.That(chosen.TracedLetters.IsRead(FONT), Is.EqualTo(hasChosen));
            Assert.That(log, Is.Empty, "nor for the fonts that are not there");
            if (hasChosen)
            {
                Assert.That(chosen.TracedLetters.Get(FONT).IsTraced, Is.True);
            }

            // The first frame has them brought to the graphics card, and no other one.
            var game = new Game(chosen, null);
            game.Frame(new FrameInput(0f));
            Assert.That(game.Shown.Soon, Is.SameAs(hasChosen ? chosen.TracedLetters.Get(FONT) : null));
            game.Frame(new FrameInput(0f));
            Assert.That(game.Shown.Soon, Is.Null);
        }

        // The last of them.
        private void WaitFor(string path)
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (!parts.Pictures.IsRead(path))
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                Thread.Sleep(1);
            }
        }
    }
}

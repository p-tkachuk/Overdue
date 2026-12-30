using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>What it keeps, what it lets go of, and how fast it is: spec.md, 5 and 6.</summary>
    public sealed class InterfaceKeepingTests
    {
        private const int LETTERS = 3000;
        private const int CHANGES = 100;
        private const int FRAMES = 30;
        private const double MOST_FOR_A_FULL_SCREEN = 4.0;

        private DrawnScreen screen;

        // What a test makes only so that something is counted.
        private object kept;

        [SetUp]
        public void Begin() => screen = new DrawnScreen(400, 240);

        [TearDown]
        public void End() => screen?.Dispose();

        [Test]
        public void ThePictureOfTheFrameBeforeIsGone()
        {
            for (int number = 0; number < 40; number++)
            {
                screen.Add(MadeUpPictures.Plain(Color.red), number * 16, 0, number * 16 + 16, 480);
            }

            screen.Draw();
            screen.AssertAt(350, 100, 'r');
            screen.Cutouts.RemoveRange(1, 39);
            screen.Draw();
            Assert.That(screen.Level.Count(color => color.r > 0), Is.EqualTo(8 * 240));
        }

        [Test]
        public void AnotherPictureInTheSamePlaceIsSeenAtOnce()
        {
            screen.Add(MadeUpPictures.Plain(new Color32(255, 0, 0, 255)), 0, 0, 640, 480);
            screen.Draw();
            screen.AssertAt(200, 120, 'r');
            screen.Cutouts.Clear();
            screen.Add(MadeUpPictures.Plain(new Color32(0, 255, 0, 255)), 0, 0, 640, 480);
            screen.Draw();
            screen.AssertAt(200, 120, 'g');
        }

        [Test]
        public void APictureThatComesAgainSoonIsNotMadeAnew()
        {
            Picture picture = MadeUpPictures.Plain(Color.red);
            screen.Add(picture, 0, 0, 640, 480);
            screen.Draw();
            HashSet<int> before = Pictures();
            screen.Cutouts.Clear();
            ShowOften(100);
            screen.Add(picture, 0, 0, 640, 480);
            screen.Draw();
            Assert.That(Pictures().Except(before), Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WhatIsNotSeenForLongIsLetGo(bool isMoving)
        {
            screen.Draw();
            long others = PixelsKept();
            ShowNewOnes(1500, isMoving);
            long before = PixelsKept() - others;
            ShowNewOnes(1500, isMoving);
            Assert.That(PixelsKept() - others, Is.LessThan(before * 1.2));
        }

        [Test]
        public void OneThatIsSeenIsNeverLetGo()
        {
            screen.Add(MadeUpPictures.Plain(new Color32(255, 0, 0, 255)), 0, 0, 640, 480);
            ShowOften(1100);
            screen.Draw();
            screen.AssertAt(200, 120, 'r');
        }

        [Test]
        public void TracedLettersStayHoweverLongTheyAreNotSeen()
        {
            Picture letters = Traced();
            screen.Add(letters, 0, 0, 640, 480);
            screen.Draw();
            HashSet<int> before = Pictures();
            screen.Cutouts.Clear();
            ShowOften(1100);
            screen.Add(letters, 0, 0, 640, 480);
            screen.Draw();
            Assert.That(Pictures().Except(before), Is.Empty);
        }

        [Test]
        public void WhatIsWantedSoonIsMadeBeforeItIsSeen()
        {
            screen.Draw();
            HashSet<int> before = Pictures();
            Picture letters = Traced();
            screen.Shown.Soon = letters;
            screen.View.Show(screen.Shown);
            HashSet<int> ready = Pictures();
            Assert.That(ready.Except(before).Count(), Is.EqualTo(1));
            screen.Shown.Soon = null;
            screen.Add(letters, 0, 0, 640, 480);
            screen.Draw();
            Assert.That(Pictures().Except(ready), Is.Empty);
            screen.AssertAt(200, 120, 'r');
        }

        [Test]
        public void NothingIsLeftInTheEnd()
        {
            screen.Dispose();
            screen = null;
            using var level = new DrawnLevel();
            level.Draw();
            int before = CountObjects();
            IInterfaceView view = InterfaceViewUnderTest.Create(level.Camera);
            level.Shown.Veil = new Vector4(1, 0, 0, 0.5f);
            Picture picture = MadeUpPictures.Plain(Color.red);
            var played = new PlayedPicture(new MadeUpPictures.Brightening().Still(), new Dice(1));
            level.Shown.Cutouts = new[]
            {
                new Cutout(picture, Vector2.Zero, new Vector2(640, 200), Vector4.One),
                new Cutout(Vector2.Zero, new Vector2(300, 100), Vector4.One),
                new Cutout(
                    played.Picture, new Vector2(0, 200), new Vector2(640, 300), Vector2.Zero, new Vector2(8, 8),
                    Vector4.One, played),
            };
            view.Show(level.Shown);
            level.Render();
            Assert.That(CountObjects(), Is.GreaterThan(before));
            InterfaceViewUnderTest.End(view);
            Assert.That(CountObjects(), Is.EqualTo(before));
            level.Render();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        [Test]
        public void ItLeavesNoGarbage()
        {
            Fill();
            ShowChanging();
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            kept = new byte[1];
            ShowChanging();
            recorder.enabled = false;
            Assert.That(recorder.sampleBlockCount, Is.EqualTo(1), "One is the test's own.");
        }

        [Test]
        public void AFullScreenIsShownInTime()
        {
            Fill();
            screen.Draw();
            double fastest = double.MaxValue;
            for (int frame = 0; frame < FRAMES; frame++)
            {
                Change(frame);
                long begun = Stopwatch.GetTimestamp();
                screen.View.Show(screen.Shown);
                fastest = Math.Min(fastest, (Stopwatch.GetTimestamp() - begun) * 1000.0 / Stopwatch.Frequency);
            }

            TestContext.WriteLine($"{fastest:0.00} ms");
            Assert.That(fastest, Is.LessThan(MOST_FOR_A_FULL_SCREEN));
        }

        private static Picture Traced()
        {
            Picture plain = MadeUpPictures.Plain(new Color32(255, 0, 0, 255));
            return new Picture(plain.Width, plain.Height, plain.Pixels, true, isTraced: true);
        }

        // Letters of five fonts, which take turns.
        private void Fill()
        {
            Picture[] fonts = Enumerable.Range(0, 5)
                .Select(font => MadeUpPictures.Of(128, 128, (across, down) => new Color32(255, (byte)across, 0, 200)))
                .ToArray();
            for (int letter = 0; letter < LETTERS; letter++)
            {
                (int across, int down) = (letter % 80 * 8, letter / 80 * 12);
                screen.Add(
                    fonts[letter / (LETTERS / CHANGES) % fonts.Length], across, down, across + 8, down + 12,
                    (letter % 16 * 8, 0, letter % 16 * 8 + 8, 12));
            }
        }

        private void ShowChanging()
        {
            for (int frame = 0; frame < FRAMES; frame++)
            {
                Change(frame);
                screen.View.Show(screen.Shown);
            }
        }

        // Each letter gets another colour.
        private void Change(int frame)
        {
            var color = new Vector4(1, frame / 100f, 1, 1);
            for (int at = 0; at < screen.Cutouts.Count; at++)
            {
                Cutout one = screen.Cutouts[at];
                screen.Cutouts[at] =
                    new Cutout(one.Picture, one.First.Place, one.Third.Place, one.PartFrom, one.PartTo, color);
            }
        }

        private void ShowOften(int times)
        {
            for (int time = 0; time < times; time++)
            {
                screen.View.Show(screen.Shown);
            }
        }

        // One in each frame that nobody has seen before.
        private void ShowNewOnes(int times, bool isMoving)
        {
            for (int time = 0; time < times; time++)
            {
                screen.Cutouts.Clear();
                Picture picture = isMoving
                    ? new MadeUpPictures.Brightening().Still()
                    : MadeUpPictures.Of(16, 16, (across, down) => new Color32(255, 0, 0, 255));
                PlayedPicture played = isMoving ? new PlayedPicture(picture, new Dice(1)) : null;
                screen.Add(picture, 0, 0, 640, 480, (0, 0, picture.Width, picture.Height), played);
                screen.View.Show(screen.Shown);
            }
        }

        // In textures of any kind.
        private static long PixelsKept() => Resources.FindObjectsOfTypeAll<Texture>().Where(IsOurs).Sum(texture =>
            (long)texture.width * texture.height * (texture is Texture2DArray many ? many.depth : 1));

        private static HashSet<int> Pictures() => new HashSet<int>(Resources.FindObjectsOfTypeAll<Texture2D>()
            .Where(IsOurs).Select(texture => texture.GetHashCode()));

        // All that Unity keeps and nobody lets go of by itself.
        private static int CountObjects() => new[]
        {
            typeof(GameObject), typeof(Mesh), typeof(Material), typeof(Texture), typeof(ScriptableObject),
        }.Sum(type => Resources.FindObjectsOfTypeAll(type).Count(IsOurs));

        // The Editor makes things of its own when it likes to.
        private static bool IsOurs(Object thing) =>
            string.IsNullOrEmpty(UnityEditor.AssetDatabase.GetAssetPath(thing)) && !IsOfEditor(thing.GetType());

        private static bool IsOfEditor(Type type) =>
            (type.Namespace ?? string.Empty).StartsWith("UnityEditor", StringComparison.Ordinal)
            || type.Assembly.GetName().Name.Contains("Editor");
    }
}

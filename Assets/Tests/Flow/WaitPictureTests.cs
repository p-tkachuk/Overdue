using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What is seen while a level is on its way (section 2 of the spec).</summary>
    public sealed class WaitPictureTests
    {
        private const string LETTERS = "graphics/fonts/conchars.pcx";
        private const string LIGHT = "gameflow/mainmenu/mm_redlight.tga at 224, 59";
        private const string PICTURE = "gameflow/maptrans/yard.tga";

        private static WaitStage OfTheYard()
        {
            var stage = new WaitStage();
            stage.Story.Variables.Set("MapLoadImage$", PICTURE);
            stage.Story.Variables.Set("MapLoadDestination$", "The town:\n The Yard");
            for (int number = 0; number < 5; number++)
            {
                stage.Story.Variables.Set($"MapLoadInfo{number}$", "hint " + number);
            }

            return stage;
        }

        [Test]
        public void TheFirstWaitSaysOneMoment()
        {
            var stage = new WaitStage(false).Begin();

            // The numbers of the letters are 72, 109, 46, 32 and 126.
            Assert.That(stage.Seen, Is.EqualTo(new[]
            {
                LETTERS + " at 260, 240 from 64, 96 size 8, 8",
                LETTERS + " at 268, 240 from 104, 112 size 8, 8",
                LETTERS + " at 276, 240 from 112, 80 size 8, 8",
                LETTERS + " at 284, 240 from 0, 80 size 8, 8",
                LETTERS + " at 292, 240 from 112, 120 size 8, 8",
            }));

            stage.Frame(0.55f);
            Assert.That(stage.Seen.Last(), Is.EqualTo(LETTERS + " at 300, 240 from 112, 80 size 8, 8"));
        }

        [Test]
        public void ADotIsAddedInEveryHalfSecondUpToFive()
        {
            var stage = new WaitStage(false).Begin();

            int[] dots = Enumerable.Range(0, 8).Select(step => stage.Frame(step == 0 ? 0.1f : 0.5f).Seen.Count - 5)
                .ToArray();

            Assert.That(dots, Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 0, 1 }));
        }

        [Test]
        public void OnlyTheFirstOneSaysIt()
        {
            var stage = new WaitStage(false).Begin(true);
            Assert.That(stage.Shows(LETTERS), Is.True);

            Assert.That(stage.Begin().Shows(LETTERS), Is.False);
            Assert.That(stage.Begin(true).Shows(LETTERS), Is.False);
        }

        [Test]
        public void BetweenScenesFourPicturesTakeTurns()
        {
            WaitStage stage = OfTheYard().Begin(true);
            Assert.That(stage.Seen, Is.EqualTo(new[] { "graphics/menu/loading1.tga at 192, 208" }));

            Assert.That(stage.At("graphics", 0.4f, 0.6f, 1.1f, 1.6f, 2.1f, 2.4f, 2.6f), Is.EqualTo(
                new[] { 1, 2, 3, 4, 1, 1, 2 }.Select(number => $"graphics/menu/loading{number}.tga at 192, 208")));
        }

        [Test]
        public void TheUsualOneShowsWhereThePlayerGoes()
        {
            WaitStage stage = OfTheYard().Begin();

            Assert.That(stage.Seen, Is.EqualTo(new[]
            {
                "gameflow/mainmenu/mm_upright.tga at 361, 50",
                "gameflow/mainmenu/mm_downright.tga at 361, 306",
                "gameflow/mainmenu/mm_upleft.tga at 122, 50",
                "gameflow/mainmenu/mm_downleft.tga at 122, 306",
                PICTURE + " at 176, 180",
                "gameflow/mainmenu/mm_littlebits.pcx at 176, 226",
                LIGHT,
                "\"hint 0\" in _anox6 at 180, 378",
                "\"The town:\" in _anox6 at 285, 127",
                "\" The Yard\" in _anox6 at 285, 136",
            }));
        }

        [Test]
        public void ALineOfTheHintIsNotBroken()
        {
            WaitStage stage = OfTheYard();
            string line = string.Concat(Enumerable.Repeat("long ", 30)) + "line";
            stage.Story.Variables.Set("MapLoadInfo0$", "a\n" + line);

            stage.Begin();

            Assert.That(stage.Shows("\"a\" in _anox6 at 180, 378"), Is.True);
            Assert.That(stage.Shows($"\"{line}\" in _anox6 at 180, 387"), Is.True);
        }

        [Test]
        public void TheLightBlinks()
        {
            WaitStage stage = OfTheYard().Begin();

            Assert.That(stage.At(LIGHT, 0.4f, 0.6f, 0.9f, 1.1f, 1.6f, 2.1f), Is.EqualTo(
                new[] { LIGHT, null, null, LIGHT, null, LIGHT }));
        }

        [Test]
        public void EachHintIsThereForFourSeconds()
        {
            WaitStage stage = OfTheYard().Begin();

            Assert.That(stage.At("\"hint", 3.9f, 4.1f, 7.9f, 8.1f, 12.1f, 16.1f, 19.9f, 20.1f), Is.EqualTo(
                new[] { 0, 1, 1, 2, 3, 4, 4, 0 }.Select(number => $"\"hint {number}\" in _anox6 at 180, 378")));
        }

        [Test]
        public void EveryWaitBeginsFromItsBeginning()
        {
            WaitStage stage = OfTheYard().Begin();
            stage.Frame(4.6f);
            Assert.That((stage.Shows("\"hint 1"), stage.Shows(LIGHT)), Is.EqualTo((true, false)));

            stage.Begin();
            Assert.That((stage.Shows("\"hint 0"), stage.Shows(LIGHT)), Is.EqualTo((true, true)));

            stage.Frame(0.6f);
            Assert.That(stage.Begin(true).Shows("graphics/menu/loading1"), Is.True);
        }

        [Test]
        public void WhatIsMissingLeavesAGap()
        {
            WaitStage stage = OfTheYard();
            stage.Painter.Missing.Add(PICTURE);
            stage.Painter.Missing.Add("gameflow/mainmenu/mm_upleft.tga");
            stage.Story.Variables.Set("MapLoadInfo0$", null);
            stage.Begin();
            Assert.That(stage.Seen, Has.Count.EqualTo(7));

            stage.Painter.Missing.Add("_anox6");
            Assert.That(stage.Begin().Seen, Has.Count.EqualTo(5));

            stage.Story.Variables.Set("MapLoadImage$", null);
            stage.Painter.Missing.Clear();
            Assert.That(stage.Begin().Seen, Has.Count.EqualTo(8));

            stage = new WaitStage(false);
            stage.Painter.Missing.Add(LETTERS);
            Assert.That(stage.Begin().Seen, Is.Empty);
        }

        [Test]
        public void WithoutAStoryNothingOfAMapIsSeen()
        {
            Assert.That(new WaitStage().BeginWithoutStory().Seen, Has.Count.EqualTo(6));
        }
    }
}

using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// Vex is asked, so that the first icon is at 222, 363. Gnaw has it, Nib the second, nobody the third.
    /// </summary>
    [TestFixture]
    public sealed class AimMarkTests
    {
        private const string LETTERS = "graphics/fonts/conchars.pcx ";
        private PlaqueStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new PlaqueStage();
            stage.Choice.Who = stage.Vex;
            stage.Choice.IsAiming = true;
            stage.Choice.Aimed = Aimed.Open;
        }

        [Test]
        public void TheAimedIconHasAMarkRoundIt()
        {
            stage.Choice.AimedIcon = 1;

            Assert.That(Marks(), Is.EqualTo("254,362 to 287,395 FF0000"));
        }

        [Test]
        public void OnAWholeSideOnlyThePlacesWithAnEnemyHaveMarks()
        {
            stage.Choice.AimedIcon = 1;
            stage.Choice.IsWholeSide = stage.Choice.IsKind = true;
            stage.Battle.AimedAt.Add(stage.Choice.Places[1]);
            stage.Paint();

            Assert.That(stage.Mark(221, 362), Does.StartWith("00FF00"));
            Assert.That(stage.Mark(270, 380), Does.StartWith("00FF00"));
            Assert.That(stage.Mark(289, 380), Is.EqualTo("none"));
            Assert.That(stage.Mark(10, 397), Is.EqualTo("none"));
        }

        [Test]
        public void APlaceWithoutAnEnemyHasNoMarkAndStillSaysWhy()
        {
            stage.Choice.AimedIcon = 2;
            stage.Choice.Aimed = Aimed.TooFar;

            Assert.That(Marks(), Is.EqualTo("none"));
            Assert.That(stage.Paint(".png"), Does.EndWith("icon_oorange.png 288,331"));
        }

        [Test]
        public void TheAimedFaceHasAFrame()
        {
            stage.Choice.AimedFace = 2;
            stage.Choice.IsKind = true;

            Assert.That(Marks(), Is.EqualTo("428,395 to 495,462 00FF00"));
            string[] places =
            {
                "430,402", "435,403", "436,402", "487,454", "488,454", "487,455", "436,455", "460,430",
            };
            Assert.That(places.Select(Mark), Is.EqualTo(new[]
            {
                "mark", "mark", "mark", "none", "mark", "mark", "mark", "none",
            }));
        }

        [Test]
        public void AFacesFrameIsNowhereTwiceAsStrong()
        {
            stage.Choice.AimedFace = 0;
            stage.Paint();

            var boxes = stage.Painter.Over.Where(one => one.First.Color.W < 1f).ToArray();
            for (int y = 395; y < 463; y++)
            {
                for (int x = 8; x < 76; x++)
                {
                    int many = boxes.Count(one => PlaqueCanvas.At(new[] { one }, x, y) != null);
                    Assert.That(many, Is.EqualTo(x < 16 || x >= 68 || y < 403 || y >= 455 ? 1 : 0), $"{x},{y}");
                }
            }
        }

        [Test]
        public void OnAWholeSideAllFacesHaveFramesAndNoIcon()
        {
            stage.Choice.AimedFace = 1;
            stage.Choice.IsWholeSide = true;
            stage.Battle.AimedAt.Add(stage.Vex);
            stage.Paint();

            Assert.That(OfAll(), Is.EqualTo("mark mark mark none none"));
        }

        [Test]
        public void AWholeSideGoesByWhomItIsAimedAtAndNotByThePlace()
        {
            stage.Choice.IsWholeSide = true;
            stage.Paint();
            Assert.That(OfAll(), Is.EqualTo("none none none mark mark"));

            stage.Battle.AimedAt.Add(stage.Oda);
            stage.Choice.AimedIcon = 1;
            stage.Paint();
            Assert.That(OfAll(), Is.EqualTo("mark mark mark none mark"));

            stage.Battle.AimedAt.Clear();
            stage.Battle.AimedAt.Add(stage.Choice.Places[1]);
            stage.Choice.AimedIcon = -1;
            stage.Choice.AimedFace = 2;
            stage.Paint();
            Assert.That(OfAll(), Is.EqualTo("none none mark mark mark"));
        }

        [TestCase(0f, "0.30")]
        [TestCase(0.05f, "0.32")]
        [TestCase(0.157f, "0.50")]
        [TestCase(0.314f, "0.70")]
        [TestCase(0.628f, "0.30")]
        public void MarksComeAndGoByTheGamesTime(float seconds, string expected)
        {
            stage.Choice.AimedIcon = 0;
            stage.Frame(0.1f, isStill: true);
            for (float left = seconds; left > 0f; left -= Clock.TICK)
            {
                stage.Frame(Math.Min(left, Clock.TICK));
            }

            stage.Paint();

            Assert.That(stage.Mark(230, 380), Is.EqualTo("FF0000 " + expected));
        }

        [Test]
        public void EveryPlaceHasItsNumberAndTheOpenOneIsBright()
        {
            stage.Choice.AimedIcon = 1;

            Assert.That(stage.Paint(LETTERS), Is.EqualTo(string.Join("; ", new[]
            {
                LETTERS + "224,364 of 8,24 size 8,8 FFFFFF alpha 0.3",
                LETTERS + "257,364 of 16,24 size 8,8 FFFFFF alpha 1",
                LETTERS + "257,374 of 112,24 size 8,8 FFFFFF alpha 1",
                LETTERS + "290,364 of 24,24 size 8,8 FFFFFF alpha 0.3",
            })));
        }

        [TestCase(Aimed.TooFar, "icon_oorange.png 255,331")]
        [TestCase(Aimed.NotClear, "icon_blos.png 255,331")]
        [TestCase(Aimed.Refused, "")]
        [TestCase(Aimed.Open, "")]
        public void OverAnEnemyWhoCannotBeReachedItSaysWhy(Aimed aimed, string expected)
        {
            stage.Choice.AimedIcon = 1;
            stage.Choice.Aimed = aimed;

            Assert.That(
                stage.Paint(".png").Replace("graphics/interface/battle/", string.Empty), Is.EqualTo(expected));
            Assert.That(stage.Paint(LETTERS).Contains("112,24"), Is.EqualTo(aimed == Aimed.Open));
            Assert.That(Marks(), Is.EqualTo("254,362 to 287,395 FF0000"));
        }

        [Test]
        public void WithoutTheIconsThereAreOnlyMarks()
        {
            stage.Choice.IsAiming = false;
            stage.Choice.AimedIcon = 1;
            stage.Choice.Aimed = Aimed.TooFar;

            Assert.That(stage.Paint(LETTERS), Is.Empty);
            Assert.That(stage.Paint(".png"), Is.Empty);
            Assert.That(Marks(), Is.EqualTo("254,362 to 287,395 FF0000"));

            stage.Choice.AimedIcon = -1;
            stage.Choice.AimedFace = 1;
            Assert.That(Marks(), Is.EqualTo("218,395 to 285,462 FF0000"));
        }

        [Test]
        public void WithoutAnybodyWhoIsAskedNothingIsMarked()
        {
            stage.Choice.Who = null;
            stage.Choice.AimedIcon = stage.Choice.AimedFace = 1;
            stage.Choice.Aimed = Aimed.TooFar;
            stage.Choice.IsWholeSide = true;

            Assert.That(stage.Paint(LETTERS), Is.Empty);
            Assert.That(stage.Paint(".png"), Is.Empty);
            Assert.That(Marks(), Is.EqualTo("none"));
        }

        // The three faces and the first two icons.
        private string OfAll() =>
            string.Join(" ", new[] { "8,395", "218,395", "428,395", "222,380", "270,380" }.Select(Mark));

        private string Mark(string at)
        {
            int[] place = at.Split(',').Select(one => int.Parse(one, CultureInfo.InvariantCulture)).ToArray();
            return stage.Mark(place[0], place[1]) == "none" ? "none" : "mark";
        }

        // The box round all that is marked, and the colour of one pixel of it.
        private string Marks()
        {
            stage.Paint();
            var found = (from y in Enumerable.Range(320, 160)
                         from x in Enumerable.Range(0, 640)
                         where stage.Mark(x, y) != "none"
                         select (X: x, Y: y)).ToArray();
            return found.Length == 0
                ? "none"
                : $"{found.Min(at => at.X)},{found.Min(at => at.Y)} to {found.Max(at => at.X)},{found.Max(at => at.Y)} "
                    + stage.Mark(found[0].X, found[0].Y).Split(' ')[0];
        }
    }
}

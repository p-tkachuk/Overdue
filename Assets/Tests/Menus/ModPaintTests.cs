using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What lies under and over the controls.</summary>
    [TestFixture]
    public sealed class ModPaintTests
    {
        private const string PLACE = "395,289 size 217,166", CYAN = "(0 240 255 255)";

        private ModStage stage;

        [SetUp]
        public void SetUp() => stage = new ModStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void WithoutAChosenColumnThereAreOnlyTheColumns()
        {
            stage.Open();

            Assert.That(stage.Under(), Is.EqualTo(new[]
            {
                "column 208,30 size 120,220 picture 1 dim", "column 351,30 size 120,220 picture 2 dim",
                "column 494,30 size 120,220 picture 0 dim",
            }));
            Assert.That(stage.Over(), Is.EqualTo(new[]
            {
                "name ApeArcadeInLines 208,30 dim", "name OtherPlanets 351,30 dim", "name ViewCinematics 494,30 dim",
            }));
        }

        [Test]
        public void TheChosenColumnIsPaintedSo()
        {
            stage.Fill().Open();
            stage.PointAt("Scenes");

            Assert.That(stage.Under().Take(3), Is.EqualTo(new[]
            {
                "column 208,30 size 120,220 picture 1", "column 351,30 size 120,220 picture 2 dim",
                "column 494,30 size 120,220 picture 0 chosen",
            }));
            Assert.That(stage.Over(), Is.EqualTo(new[]
            {
                "name ApeArcadeInLines 208,30", "name OtherPlanets 351,30 dim", "name ViewCinematics 494,30 chosen",
            }));
        }

        [Test]
        public void GamesWithoutAChosenRow()
        {
            stage.Fill().Open();
            stage.PointAt("Games");

            Assert.That(stage.Under().Skip(3), Is.EqualTo(new[]
            {
                "panel 208,255 size 406,202",
                "picture fs_alphasquare.tga 208,30 size 120,220: 255 255 255 230",
                "panel 213,69 size 110,165",
                "fill 208,255 to 614,279: 48 48 48 255",
                "line _main12 397,260: ArcadeGame",
                "panel " + PLACE,
                $"line _anox10 215,284: SelectedGame {CYAN}",
                "line anoxthin 223,294: NoneSelected",
                $"picture fs_apegame.tga {PLACE}: white",
            }));
        }

        [Test]
        public void ScenesWithoutAChosenRow()
        {
            stage.Fill().Open();
            stage.PointAt("Scenes");

            Assert.That(stage.Under().Skip(3), Is.EqualTo(new[]
            {
                "panel 208,255 size 406,202",
                "picture fs_alphasquare.tga 494,30 size 120,220: 255 255 255 230",
                "panel 499,69 size 110,168",
                "fill 208,255 to 614,279: 48 48 48 255",
                "line _main12 388,260: ViewCinematic",
                "panel " + PLACE,
                $"picture fs_viewcine.tga {PLACE}: white",
            }));
        }

        [Test]
        public void AChosenGameIsToldOf()
        {
            stage.Fill().Open();

            stage.Choose("games", 0);
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                $"line _anox10 215,284: SelectedGame {CYAN}",
                "line anoxthin 223,294: Ball",
                "flow anoxthin 223,312 from 223 to 382,441: Keep it up!",
                $"picture graphics/ball.tga {PLACE}: white",
            }), "the picture lies over a name that is too long");

            stage.Choose("games", 1);
            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                $"line _anox10 215,284: SelectedGame {CYAN}",
                "line anoxthin 223,294: Dice",
                $"picture fs_apegame.tga {PLACE}: white",
            }), "one that has no more than a name");
        }

        [Test]
        public void AGameWhosePictureIsNotThereHasTheUsualOne()
        {
            stage.Fill().Open();
            stage.Painter.Missing = "graphics/ball.tga";

            stage.Choose("games", 0);

            Assert.That(
                stage.Under().Where(one => one.Contains("picture") && one.Contains(PLACE)),
                Is.EqualTo(new[] { $"picture fs_apegame.tga {PLACE}: white" }));
        }

        [TestCase(0, "The fall")]
        [TestCase(1, "The rise")]
        public void AChosenSceneIsToldOf(int row, string title)
        {
            stage.Fill().Open();

            stage.Choose("scenes", row);

            Assert.That(stage.Under().Skip(9), Is.EqualTo(new[]
            {
                $"picture fs_viewcine.tga {PLACE}: white",
                $"line _anox10 215,284: SelectedCinematic({row}) {CYAN}",
                $"flow _anox10 223,306 from 223 to 382,441: {title}",
            }));
        }

        [TestCase("Games", "games", "panel 213,69 size 110,165")]
        [TestCase("Scenes", "scenes", "panel 499,69 size 110,168")]
        public void TheFrameOfAListIsLitWhileItHasTheKeys(string column, string list, string frame)
        {
            stage.Fill().Open();
            stage.PointAt(column);
            stage.PointAt(list);
            Assert.That(stage.Under(), Has.Exactly(1).EqualTo(frame + " lit"));

            stage.PointAtNothing();
            Assert.That(stage.Under(), Has.Exactly(1).EqualTo(frame));
        }

        [Test]
        public void WithoutMoreThanPlainPicturesTwoThingsAreMissing()
        {
            stage.Settings.Fancy = 0f;
            stage.Fill().Open();
            stage.PointAt("Games");

            string[] painted = stage.Under();

            Assert.That(painted.Take(3), Is.EqualTo(new[]
            {
                "column 208,30 size 120,220 no picture chosen", "column 351,30 size 120,220 no picture dim",
                "column 494,30 size 120,220 no picture",
            }));
            Assert.That(painted, Has.None.Contains("fs_alphasquare"));
            Assert.That(painted, Has.Exactly(1).Contains("fs_apegame"), "that one stays");
        }

        [TestCase(0.5f)]
        [TestCase(-1f)]
        [TestCase(2f)]
        public void PicturesAreLeftOutOnlyWithTheNumber0(float number)
        {
            stage.Settings.Fancy = number;
            stage.Fill().Open();
            stage.PointAt("Games");

            string[] painted = stage.Under();

            Assert.That(painted[0], Is.EqualTo("column 208,30 size 120,220 picture 1 chosen"));
            Assert.That(painted, Has.Exactly(1).Contains("fs_alphasquare"));
        }

        [Test]
        public void WithoutFontsNothingIsWritten()
        {
            stage.Fill().Open();
            stage.Choose("games", 0);
            stage.Painter.HasFonts = false;

            Assert.That(stage.Under().Skip(3), Is.EqualTo(new[]
            {
                "panel 208,255 size 406,202",
                "picture fs_alphasquare.tga 208,30 size 120,220: 255 255 255 230",
                "panel 213,69 size 110,165 lit",
                "fill 208,255 to 614,265: 48 48 48 255",
                "panel 395,275 size 217,180",
                "picture graphics/ball.tga 395,275 size 217,180: white",
            }));

            stage.Choose("scenes", 1);
            Assert.That(stage.Under(), Has.None.StartsWith("line").And.None.StartsWith("flow"));
        }
    }
}

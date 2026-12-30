using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Menus;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The column with the difficulties, what they lead to, and what is said about them.</summary>
    [TestFixture]
    public sealed class NewGameTests
    {
        private GamesStage stage;

        [SetUp]
        public void SetUp() => stage = new GamesStage();

        [TestCase("ReallyEasy", 70, "StartEasyGame", Difficulty.Easy)]
        [TestCase("NormalDifficulty", 129, "StartNormalGame", Difficulty.Normal)]
        [TestCase("WayTooHard", 188, "StartHardGame", Difficulty.Hard)]
        public void OutsideAGameItBeginsWhenTheMenuIsGone(string text, int top, string help, Difficulty difficulty)
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Open();
            stage.PointAtColumn(0);
            PushButton button = stage.Button(text);
            Assert.That((button.X, button.Y, button.Width, button.Height, button.Font, button.Help),
                Is.EqualTo((220, top, 96, 48, "_main12", help)));
            Assert.That((button.IsWrapped, button.IsStretched), Is.EqualTo((true, true)));
            string[] pictures = { button.Picture, button.BrightPicture, button.PressedPicture, button.DimPicture };
            Assert.That(pictures.Select(one => one.ToLowerInvariant()),
                Is.All.EqualTo("graphics/interface/fatstat/fs_alphasquare.tga"));

            button.Clicked();

            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; close"));
            stage.Desk.Then();
            Assert.That(stage.Taken(), Is.EqualTo($"new game {difficulty}"));
        }

        [Test]
        public void InAGameThePlayerIsAskedBefore()
        {
            stage.Open();
            stage.Taken();

            stage.Button("WayTooHard").Clicked();

            Question question = stage.Desk.Question;
            Assert.That((question.Title, question.Text, question.Help),
                Is.EqualTo(("NewGame", "AbortGameWarning", "NewGameQuestion")));
            Assert.That(question.Answers.Select(one => $"{one.Name} {one.Help}"), Is.EqualTo(new[]
            {
                "Yes NewGameYesHelp", "No KeepPlayingTheCurrentGame",
            }));
            stage.Desk.Answer(1);
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask NewGame"));
            stage.Button("WayTooHard").Clicked();
            stage.Desk.Answer(0);
            stage.Desk.Then();
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask NewGame; close; new game Hard"));
        }

        [Test]
        public void AfterSavingNothingIsAsked()
        {
            stage.Open();
            stage.Slots()[0].Clicked();
            stage.Frame();
            stage.Taken();
            Assert.That(stage.Desk.HasSaved, "for the other pages too");

            stage.Button("ReallyEasy").Clicked();
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; close"));

            stage.Page.Hide();
            stage.Open();
            stage.Taken();
            stage.Button("ReallyEasy").Clicked();
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask NewGame"), "but in the next menu");
        }

        [Test]
        public void WhoHasSavedIsNotAskedWhicheverPageSaysSo()
        {
            stage.Open();
            stage.Desk.HasSaved = true;
            stage.Taken();

            stage.Button("ReallyEasy").Clicked();

            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; close"));
        }

        [Test]
        public void ASaveThatFailedIsNone()
        {
            stage.Flow.CanWrite = false;
            stage.Open();
            stage.Slots()[0].Clicked();
            stage.Frame();
            stage.Taken();

            stage.Button("ReallyEasy").Clicked();

            Assert.That(stage.Taken(), Does.EndWith("ask NewGame"));
            Assert.That(stage.Desk.HasSaved, Is.False);
        }

        [Test]
        public void WithoutADifficultyThePlayerIsToldToChooseOne()
        {
            stage.Open();
            stage.PointAtColumn(0);

            string noise = "part textures/joey/proc_whitenoise.atd ";
            Assert.That(stage.Under(stage.Page).Skip(4), Is.EqualTo(new[]
            {
                "panel 395,289 size 217,166",
                "fill 208,255 614,279: 48 48 48 255",
                "line _main12 379,260: StartNewUniverse",
                noise + "395,289 of 0,0 size 60,60: 255 255 255 153",
                noise + "395,349 of 0,0 size 60,60: 255 255 255 153",
                noise + "395,409 of 0,0 size 60,46: 255 255 255 153",
                noise + "455,289 of 0,0 size 60,60: 255 255 255 153",
                noise + "455,349 of 0,0 size 60,60: 255 255 255 153",
                noise + "455,409 of 0,0 size 60,46: 255 255 255 153",
                noise + "515,289 of 0,0 size 60,60: 255 255 255 153",
                noise + "515,349 of 0,0 size 60,60: 255 255 255 153",
                noise + "515,409 of 0,0 size 60,46: 255 255 255 153",
                noise + "575,289 of 0,0 size 37,60: 255 255 255 153",
                noise + "575,349 of 0,0 size 37,60: 255 255 255 153",
                noise + "575,409 of 0,0 size 37,46: 255 255 255 153",
                "middle _main12 215,284 in 175,173: SelectAGameDifficulty",
            }));
        }

        [TestCase("ReallyEasy", "fs_reallyeasy.tga",
            "EnemiesDealLessDamageToPlayers PlayersDealMoreDamageToEnemies SaveGameAnywhereDuringFreePlay")]
        [TestCase("NormalDifficulty", "fs_normal.tga",
            "EnemiesAndPlayersDealNormalDamage SaveGamePossibleOnlyAtTimeminders")]
        [TestCase("WayTooHard", "fs_waytoohard.tga",
            "EnemiesDealMoreDamageToPlayers PlayersDealLessDamageToEnemies SaveGamePossibleOnlyAtTimeminders "
            + "ForExperiencedPlayers")]
        public void TheDifficultyWithTheKeysIsDescribed(string name, string picture, string lines)
        {
            stage.Open();
            stage.PointAtColumn(0);
            stage.Board.WithKeys = stage.Button(name);

            // Each text is one line of 10 here, and 5 are between two.
            string[] written = lines.Split(' ').SelectMany((line, at) => new[]
            {
                $"line _anox6 215,{297 + 15 * at}: @", $"flow anoxthin 223,{294 + 15 * at} from 223 to 390: {line}",
            }).ToArray();
            string title = $"line _anox10 215,284: {name} (0 240 255 255)";
            Assert.That(stage.Under(stage.Page).Skip(7), Is.EqualTo(
                new[] { title }.Concat(written).Append($"picture {picture} 395,289 size 217,166: white")));
        }
    }
}

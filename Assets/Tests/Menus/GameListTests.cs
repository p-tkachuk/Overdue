using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Menus;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The list of saved games, how one goes on with one, and what is said about it.</summary>
    [TestFixture]
    public sealed class GameListTests
    {
        private const long HOUR = 3_600_000L, MINUTE = 60_000L;

        private GamesStage stage;

        [SetUp]
        public void SetUp() => stage = new GamesStage();

        [Test]
        public void TheListShowsAllInTheirOrder()
        {
            stage.Flow.Add(30, "The harbour\nLate", 12L * HOUR + 7L * MINUTE + 59_999L);
            stage.Flow.Add(2, "one|two|three", 59_999L);
            stage.Flow.Add(1, "alone", 100L * HOUR);
            stage.Flow.Add(3, string.Empty);
            stage.Open();
            stage.PointAtColumn(1);

            PickList list = stage.List;
            Assert.That(list.Rows.Select(row => row.Cells.Single()), Is.EqualTo(new[]
            {
                "12:07 *Late", "0:00 *three", "100:00 *alone", "0:00 *",
            }));
            Assert.That((list.X, list.Y, list.Width, list.Height, list.Font, list.Chosen),
                Is.EqualTo((356, 69, 110, 168, "_anox6", -1)));
            Assert.That(list.Columns, Is.EqualTo(new[] { 105 }));
            Assert.That(list.TextColor.Value * 255f, Is.EqualTo(new System.Numerics.Vector4(0f, 240f, 255f, 255f)));
            Assert.That(list.ChosenColor * 255f, Is.EqualTo(new System.Numerics.Vector4(0f, 88f, 95f, 255f)));
        }

        [Test]
        public void AStartedRowIsLoadedWhenTheMenuIsGone()
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Flow.Add(5, "a");
            stage.Flow.Add(8, "b");
            stage.Open();
            stage.List.Chosen = 1;
            stage.List.HasChosen();
            Assert.That(stage.Taken(), Is.EqualTo("sound movesel3.wav"));

            stage.List.Started();

            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; close"));
            stage.Desk.Then();
            Assert.That(stage.Taken(), Is.EqualTo("load name8"));
        }

        [Test]
        public void InAGameThePlayerIsAskedBefore()
        {
            stage.Flow.Add(5, "a");
            stage.Open();
            stage.Taken();
            stage.List.Chosen = 0;
            stage.List.Started();

            Question question = stage.Desk.Question;
            Assert.That((question.Title, question.Text, question.Help),
                Is.EqualTo(("RestoreGame", "RestoreGameWarning", "RestoreQuestion")));
            Assert.That(question.Answers.Select(one => $"{one.Name} {one.Help}"), Is.EqualTo(new[]
            {
                "Yes RestoreYesHelp", "No KeepPlayingTheCurrentGame",
            }));
            stage.Desk.Answer(0);
            stage.Desk.Then();
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask RestoreGame; close; load name5"));
        }

        [Test]
        public void AfterSavingNothingIsAsked()
        {
            stage.Open();
            stage.Slots()[0].Clicked();
            stage.Frame();
            stage.Taken();
            stage.List.Chosen = 0;

            stage.List.Started();

            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; close"));
        }

        [Test]
        public void TheSavedGamesAreAskedForOnlyWhenTheyCanBeOthers()
        {
            stage.Flow.Add(5, "a");
            stage.Page.Open(stage.Desk);
            Assert.That(stage.Flow.Reads, Is.Zero, "not as the menu opens");
            stage.Page.Show(0);
            stage.Frame();
            stage.PointAtColumn(1);
            stage.List.Chosen = 0;
            stage.Under(stage.Page);
            stage.Frame();
            Assert.That(stage.Flow.Reads, Is.EqualTo(1));

            stage.Settings.User = "zoe";
            stage.Flow.Games.Clear();
            stage.Flow.Add(1, "hers");
            stage.List.Top = 3;
            stage.Frame();
            stage.Frame();

            Assert.That(stage.Flow.Reads, Is.EqualTo(2));
            Assert.That((stage.List.Rows.Single().Cells[0], stage.List.Chosen, stage.List.Top),
                Is.EqualTo(("0:00 *hers", -1, 0)));
            Assert.That(stage.Slots()[0].Text, Is.EqualTo("hers (00:00)"));
        }

        [Test]
        public void WithoutAChosenRowOnlyTheGameThatIsPlayedIsTold()
        {
            stage.Settings.Set("u_usefancy2dgraphics", 1f);
            stage.Desk.Story.Variables.Set("MapLoadDestination$", "The old\\nmill\n\nby\\Nnight\nfour\nfive");
            stage.Open();
            stage.Desk.Story.Variables.Set("MapLoadDestination$", "Later");
            stage.PointAtColumn(1);

            Assert.That(stage.Under(stage.Page).Skip(4), Is.EqualTo(new[]
            {
                "picture fs_alphasquare.tga 351,30 size 120,220: 255 255 255 230",
                "panel 356,69 size 110,168",
                "fill 208,255 614,279: 48 48 48 255",
                "line _main12 367,260: RestoreSavedUniverse",
                "line _anox10 215,284: SelectedSlot (0 240 255 255)",
                "line _anox10 215,375: CurrentGame (0 240 255 255)",
                "cut anoxthin 223,385 in 350: The old",
                "cut anoxthin 223,393 in 350: mill",
                "cut anoxthin 223,401 in 350: by",
                "cut anoxthin 223,409 in 350: night",
                "cut anoxthin 223,417 in 350: four",
            }));
        }

        [Test]
        public void OneThatTheGameMadeByItselfHasNoMark()
        {
            stage.Flow.AddAlone("newsave00000001", "The Yard|Behind the house|Party: Tam(7)", HOUR);
            stage.Flow.AddAlone("newsave00000002", "auto: hall|(autosave) map hall|Party: Tam(7)");
            stage.Flow.AddAlone("newsave00000003", "alone");
            stage.Flow.AddAlone("newsave00000004", "The Yard\nBehind|the house");
            stage.Flow.Add(1, "The Yard|Behind");
            stage.Open();
            stage.PointAtColumn(1);

            Assert.That(stage.List.Rows.Select(row => row.Cells.Single()), Is.EqualTo(new[]
            {
                "1:00 The Yard", "0:00 auto: hall", "0:00 alone", "0:00 The Yard", "0:00 *Behind",
            }));
            stage.Taken();
            stage.List.Chosen = 1;
            stage.List.Started();
            stage.Desk.Answer(0);
            stage.Desk.Then();
            Assert.That(stage.Taken(), Does.EndWith("load newsave00000002"));
        }

        [Test]
        public void OneThatTheGameMadeByItselfIsToldPieceByPiece()
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Flow.AddAlone("newsave0000000A", "The Yard|Behind the house|Party: Tam(7), Oda(12)", MINUTE);
            stage.Open();
            stage.PointAtColumn(1);
            stage.List.Chosen = 0;

            Assert.That(stage.Under(stage.Page).Skip(7), Is.EqualTo(new[]
            {
                "line _anox10 215,284: SelectedSlotNamedThe Yard (0 240 255 255)",
                "cut anoxthin 223,294 in 350: DateFile(2001-02-03 04:05:06, newsave0000000A.sav)",
                "cut anoxthin 223,302 in 350: GameTime(0:01:00)",
                "cut anoxthin 223,310 in 350: Behind the house",
                "cut anoxthin 223,318 in 350: Party: Tam(7), Oda(12)",
                "line _anox10 215,375: CurrentGame (0 240 255 255)",
                "line anoxthin 223,385: NotInAGame",
            }));
        }

        [Test]
        public void APieceWithNothingInItIsALineToo()
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Flow.AddAlone("newsave0000000A", "|the yard||Party: Tam(7)");
            stage.Open();
            stage.PointAtColumn(1);
            stage.List.Chosen = 0;

            Assert.That(stage.List.Rows.Single().Cells.Single(), Is.EqualTo("0:00 "));
            string[] painted = stage.Under(stage.Page);
            Assert.That(painted[7], Is.EqualTo("line _anox10 215,284: SelectedSlotNamed (0 240 255 255)"));
            Assert.That(painted, Has.Member("cut anoxthin 223,310 in 350: the yard"));
            Assert.That(painted, Has.Member("cut anoxthin 223,326 in 350: Party: Tam(7)"));
        }

        [TestCase("north|gate\nmorning", "SelectedSlotNamed*morning", "north gate")]
        [TestCase("alone", "SelectedSlotNamed*alone", "alone")]
        public void AChosenRowIsTold(string comment, string title, string rest)
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Flow.Add(4, "other");
            stage.Flow.Add(6, comment, 2L * HOUR + 3L * MINUTE + 4_999L, 781);
            stage.Open();
            stage.PointAtColumn(1);
            stage.List.Chosen = 1;
            stage.Board.WithKeys = stage.List;

            string[] painted = stage.Under(stage.Page);
            Assert.That(painted[4], Is.EqualTo("panel 356,69 size 110,168 lit"));
            Assert.That(painted.Skip(7), Is.EqualTo(new[]
            {
                $"line _anox10 215,284: {title} (0 240 255 255)",
                "cut anoxthin 223,294 in 350: DateFile(2001-02-03 17:06:06, file6)",
                "cut anoxthin 223,302 in 350: GameTime(2:03:04)",
                "cut anoxthin 223,310 in 350: ManualSavegame",
                $"cut anoxthin 223,318 in 350: {rest}",
                "line _anox10 215,375: CurrentGame (0 240 255 255)",
                "line anoxthin 223,385: NotInAGame",
            }));
        }
    }
}

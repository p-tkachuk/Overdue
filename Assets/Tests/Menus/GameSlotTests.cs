using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>The nine slots, how a game is saved, and what is said about each.</summary>
    [TestFixture]
    public sealed class GameSlotTests
    {
        private GamesStage stage;

        [SetUp]
        public void SetUp() => stage = new GamesStage();

        [Test]
        public void EachSlotSaysWhatIsInIt()
        {
            stage.Flow.Add(12, "not one of the nine");
            stage.Flow.Add(3, "The harbour\\nLate\n", 7_260_000L);
            stage.Flow.Add(9, "|", 360_000_000L);
            stage.Flow.Add(1, "\n", 59_999L);
            stage.Flow.Add(2, "a\nb\nc\nd\ne\nf");
            stage.Open();
            stage.PointAtColumn(2);

            PushButton[] slots = stage.Slots();
            Assert.That(slots.Select(one => one.Text), Is.EqualTo(new[]
            {
                "NoComment (00:00)", "e (00:00)", "Late (02:01)", "EmptySlot", "EmptySlot", "EmptySlot", "EmptySlot",
                "EmptySlot", "| (100:00)",
            }));
            Assert.That(slots.Select((one, at) => (one.X, one.Y - 19 * at, one.Height, one.Font, one.IsStretched)),
                Is.All.EqualTo((496, 59, 19, "_anox6", true)));
            Assert.That(slots.All(one => !one.IsWrapped));
            Assert.That(slots.Select(one => one.Help),
                Is.EqualTo(Enumerable.Range(1, 9).Select(slot => $"SaveYourGameToSlot({slot})")));
            Assert.That(slots.Select(one => one.Picture.ToLowerInvariant()),
                Is.All.EqualTo("graphics/interface/fatstat/fs_alphasquare.tga"));
        }

        [Test]
        public void AnEmptySlotIsWrittenWithoutAQuestion()
        {
            stage.Open();
            stage.Machine.Taken(new Picture(4, 2, new byte[32], false));
            stage.PointAtColumn(2);
            stage.Taken();

            stage.Slots()[6].Clicked();
            stage.Frame();

            Assert.That(stage.Taken(),
                Is.EqualTo("sound okay.wav; save 7 with 4 2; say GameSaved for 3; sound processing.wav"));
            Assert.That(stage.Slots()[6].Text, Is.EqualTo("Now (00:01)"));
            Assert.That(stage.List.Rows.Single().Cells[0], Is.EqualTo("0:01 *Now"));
            Assert.That(stage.Seen, Has.Length.EqualTo(9), "the menu stays as it is");
        }

        [Test]
        public void AFullSlotIsWrittenWhenThePlayerAgrees()
        {
            stage.Flow.Add(1, "a");
            stage.Open();
            stage.Taken();
            stage.Slots()[0].Clicked();

            Question question = stage.Desk.Question;
            Assert.That((question.Title, question.Text, question.Help),
                Is.EqualTo(("SaveGame", "OverwriteSlotWarning", "OverwriteQuestion")));
            Assert.That(question.Answers.Select(one => $"{one.Name} {one.Help}"), Is.EqualTo(new[]
            {
                "Yes OverwriteTheExistingSavedGame", "No OverwriteNoHelp",
            }));
            stage.Desk.Answer(1);
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask SaveGame"));
            stage.Slots()[0].Clicked();
            stage.Desk.Answer(0);
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo(
                "sound okay.wav; ask SaveGame; save 1 with nothing; say GameSaved for 3; sound processing.wav"));
        }

        [Test]
        public void ThePlayerIsToldWhenItIsWrittenAndNotBefore()
        {
            stage.Flow.WritesAtOnce = false;
            stage.Open();
            stage.PointAtColumn(2);
            stage.Taken();

            stage.Slots()[6].Clicked();
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; save 7 with nothing"));
            Assert.That((stage.Slots()[6].Text, stage.Desk.HasSaved), Is.EqualTo(("EmptySlot", false)));

            stage.Flow.Write();
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo("say GameSaved for 3; sound processing.wav"));
            Assert.That((stage.Slots()[6].Text, stage.Desk.HasSaved), Is.EqualTo(("Now (00:01)", true)));

            stage.Frame();
            Assert.That(stage.Taken(), Is.Empty, "once");
        }

        [Test]
        public void OfTwoInARowEachIsToldOf()
        {
            stage.Flow.WritesAtOnce = false;
            stage.Open();
            stage.Taken();
            stage.Slots()[0].Clicked();
            stage.Slots()[1].Clicked();
            Assert.That(stage.Taken(), Is.EqualTo(
                "sound okay.wav; save 1 with nothing; sound okay.wav; save 2 with nothing"));

            stage.Flow.Write();
            stage.Flow.CanWrite = false;
            stage.Flow.Write();
            stage.Frame();

            Assert.That(stage.Taken(), Is.EqualTo("say GameSaved for 3; sound processing.wav"));
            Assert.That(stage.Slots().Take(2).Select(one => one.Text), Is.EqualTo(new[] { "Now (00:01)", "EmptySlot" }));
        }

        [Test]
        public void WhoHasLeftThePageHearsItAndIsToldInTheSameMenu()
        {
            stage.Flow.WritesAtOnce = false;
            stage.Open();
            stage.Slots()[0].Clicked();
            stage.Page.Hide();
            stage.Taken();
            int reads = stage.Flow.Reads;

            stage.Flow.Write();
            stage.Page.GoOn();

            Assert.That(stage.Taken(), Is.EqualTo("say GameSaved for 3; sound processing.wav"));
            Assert.That(stage.Desk.HasSaved, Is.True);
            Assert.That(stage.Flow.Reads, Is.EqualTo(reads), "nobody sees the list");
            stage.Page.GoOn();
            Assert.That(stage.Taken(), Is.Empty, "once");
        }

        [Test]
        public void OneThatIsWrittenInTheNextMenuIsHeardAndListedThere()
        {
            stage.Flow.WritesAtOnce = false;
            stage.Open();
            stage.Slots()[0].Clicked();
            stage.Page.Hide();
            stage.Open();
            stage.Taken();

            stage.Flow.Write();
            stage.Frame();

            Assert.That(stage.Taken(), Is.EqualTo("sound processing.wav"));
            Assert.That((stage.Slots()[0].Text, stage.Desk.HasSaved), Is.EqualTo(("Now (00:01)", false)));
        }

        [Test]
        public void WhenItCannotBeWrittenNothingIsSaid()
        {
            stage.Flow.CanWrite = false;
            stage.Open();
            stage.Taken();

            stage.Slots()[1].Clicked();
            stage.Frame();

            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; save 2 with nothing"));
            Assert.That(stage.Flow.Reads, Is.EqualTo(1));
        }

        [Test]
        public void EachMenuHasAPhotographOfItsOwn()
        {
            stage.Open();
            stage.Machine.Taken(new Picture(4, 2, new byte[32], false));
            stage.Page.Hide();
            stage.Open();
            stage.Taken();

            stage.Slots()[0].Clicked();
            stage.Machine.Taken(new Picture(1, 3, new byte[12], false));
            stage.Slots()[1].Clicked();

            Assert.That(stage.Taken(), Does.Contain("save 1 with nothing").And.Contain("save 2 with 1 3"));
        }

        [Test]
        public void TheSlotWithTheKeysIsTold()
        {
            stage.Flow.Add(2, "The harbour\nBehind the ships\nLate");
            stage.Flow.Shots[2] = 5;
            Choose(1);

            List<string> painted = stage.Under(stage.Page).Skip(4).ToList();
            Assert.That(painted, Is.EqualTo(new[]
            {
                "panel 395,289 size 217,166",
                "fill 208,255 614,279: 48 48 48 255",
                "line _main12 370,260: SaveCurrentUniverse",
                "line _anox10 215,284: SelectedSlot (0 240 255 255)",
                "cut anoxthin 223,294 in 175: The harbour",
                "cut anoxthin 223,302 in 175: Behind the ships",
                "line _anox10 215,375: CurrentGame (0 240 255 255)",
                "cut anoxthin 223,385 in 175: Here",
                "shot 5 395,289 612,455: white",
            }));
        }

        [TestCase(1, "only", "cut anoxthin 223,294 in 175: only")]
        [TestCase(1, "\n", "line anoxthin 223,294: NothingInSlot")]
        [TestCase(2, "", "line anoxthin 223,294: NothingInSlot")]
        public void ASlotWithLessIsToldToo(int slot, string comment, string told)
        {
            stage.Flow.Add(1, comment);
            Choose(slot - 1);

            string[] painted = stage.Under(stage.Page).Skip(8).ToArray();
            Assert.That(painted[0], Is.EqualTo(told));
            Assert.That(painted.Skip(3).Count(one => one.StartsWith("part textures/joey/proc_whitenoise.atd")),
                Is.EqualTo(12), "noise in place of the picture");
        }

        [Test]
        public void WithoutTheKeysNoSlotIsTold()
        {
            stage.Flow.Add(1, "a");
            stage.Flow.Shots[1] = 5;
            stage.Open();
            stage.PointAtColumn(2);

            Assert.That(stage.Under(stage.Page)[8], Does.Contain("CurrentGame"));
            Assert.That(stage.Under(stage.Page).Last(), Does.StartWith("part textures"));
        }

        [Test]
        public void APictureIsSeenAsSoonAsItHasBeenRead()
        {
            stage.Flow.Add(1, "a");
            Choose(0);
            Assert.That(stage.Under(stage.Page).Last(), Does.StartWith("part textures"), "noise until then");
            stage.Flow.Shots[1] = 5;
            Assert.That(stage.Under(stage.Page).Last(), Does.StartWith("shot 5"));

            stage.Flow.Shots[1] = 6;
            stage.Slots()[0].Clicked();
            stage.Desk.Answer(0);
            stage.Frame();
            stage.Board.WithKeys = stage.Slots()[0];
            Assert.That(stage.Under(stage.Page).Last(), Does.StartWith("shot 6"));
        }

        private void Choose(int slot)
        {
            stage.Desk.Story.Variables.Set("MapLoadDestination$", "Here");
            stage.Open();
            stage.PointAtColumn(2);
            stage.Board.WithKeys = stage.Slots()[slot];
        }
    }
}

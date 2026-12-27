using System.Linq;
using NUnit.Framework;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>The page on which names rise (section 9).</summary>
    public sealed class CreditsPageTests
    {
        private const string USUAL = "gameflow/anox_credits.txt";
        private const string LAST = "gameflow/anox_end_credits.txt";

        // The frames that bring the first line from 455 up to 260: 6.5 seconds.
        private const int TO_MIDDLE = 416;

        private Clock clock;
        private MenuFiles files;
        private MenuStage stage;

        [SetUp]
        public void SetUp()
        {
            clock = new Clock();
            files = new MenuFiles();
            stage = new MenuStage();
        }

        [TestCase("A name", "line _standardthin 397,260: A name (160 160 160 255)")]
        [TestCase("Five5", "line _standardthin 400,260: Five5 (160 160 160 255)")]
        [TestCase("@Head", "line _main12 402,260: Head (255 153 25 255)")]
        [TestCase("*Star", "line _standardthin 402,260: Star (255 153 25 255)")]
        [TestCase("Left;Right", "line _standardthin 288,260: Left (160 160 160 255)",
            "line _standardthin 514,260: Right (160 160 160 255)")]
        [TestCase(">Left;<Right", "line _standardthin 372,260: Left (160 160 160 255)",
            "line _standardthin 432,260: Right (160 160 160 255)")]
        [TestCase("<Left;>Right", "line _standardthin 205,260: Left (160 160 160 255)",
            "line _standardthin 615,260: Right (160 160 160 255)")]
        [TestCase(";<Right", "line _standardthin 432,260: Right (160 160 160 255)")]
        [TestCase(";Right", "line _standardthin 400,260: Right (160 160 160 255)")]
        [TestCase("Left;", "line _standardthin 402,260: Left (160 160 160 255)")]
        public void ASignSaysHowAPartLooksAndWhereItStands(string line, params string[] painted)
        {
            CreditsPage page = Shown(line);

            Frames(page, TO_MIDDLE);

            Assert.That(stage.Painter.Read(page.PaintUnder), Is.EqualTo(painted));
            Assert.That(stage.Painter.Read(page.PaintOver), Is.Empty);
        }

        [Test]
        public void TheLinesRiseTwentyApartAndAreBrightestInTheMiddle()
        {
            CreditsPage page = Shown("a\r\nb\n;\r\n\r\nc\r\n");

            Assert.That(Painted(page), Is.EqualTo(new[] { "a 455 (160 160 160 28)", "b 475 (160 160 160 5)" }));
            Frames(page, 64);

            Assert.That(Painted(page), Is.EqualTo(
                new[] { "a 425 (160 160 160 63)", "b 445 (160 160 160 40)" }));
            Frames(page, 32);
            Assert.That(Painted(page).Last(), Is.EqualTo("c 470 (160 160 160 11)"));
        }

        [Test]
        public void TheyAreSeenBelowFortyAndBeginAnewWhenTheLastHasGone()
        {
            CreditsPage page = Shown("a");
            Frames(page, 885);
            Assert.That(Painted(page).Single(), Does.StartWith("a 40 "));

            Frames(page, 1);

            Assert.That(Painted(page).Single(), Does.StartWith("a 455 "));
        }

        [Test]
        public void EachByteOfTheFileIsALetter()
        {
            CreditsPage page = Shown("Zo\u00eb\u0093");

            Assert.That(Painted(page).Single(), Does.StartWith("Zo\u00eb\u0093 455 "));
        }

        [Test]
        public void TheyBeginAnewWithEachShow()
        {
            CreditsPage page = Shown("a");
            Frames(page, 100);

            page.Hide();
            page.Show(0);

            Assert.That(Painted(page).Single(), Does.StartWith("a 455 "));
        }

        [TestCase(0, true, "usual")]
        [TestCase(1, true, "last")]
        [TestCase(1, false, "usual")]
        public void AtTheEndOfTheGameOthersAreShown(int number, bool isThere, string shown)
        {
            files.Put(USUAL, "usual");
            if (isThere)
            {
                files.Put(LAST, "last");
            }

            stage.Story.Variables.Set("anox_play_end_credits", number);

            Assert.That(Painted(Opened()).Single(), Does.StartWith(shown + " "));
        }

        [TestCase(null, false)]
        [TestCase("\r\n\r\n", false)]
        [TestCase("a", true)]
        public void WithoutALineItCannotBeOpened(string text, bool canOpen)
        {
            var page = new CreditsPage(text == null ? new MenuFiles() : files, new MenuTexts(), stage.Painter, clock);
            files.Put(USUAL, text ?? string.Empty);

            page.Open(Desk());

            Assert.That(page.CanOpen, Is.EqualTo(canOpen));
        }

        [Test]
        public void ItHasNothingToWork()
        {
            CreditsPage page = Shown("a");

            Assert.That(page.Name, Is.EqualTo("Credits"));
            Assert.That(page.Help, Is.EqualTo("ViewTheCreditsListForAnachronox"));
            Assert.That(page.First ?? page.Last, Is.Null);
            Assert.That(page.Press("ENTER", HeldKeys.None), Is.False);
            Assert.That(page.MayLeave(true, null), Is.True);
        }

        private CreditsPage Shown(string text)
        {
            files.Put(USUAL, text);
            return Opened();
        }

        private CreditsPage Opened()
        {
            var page = new CreditsPage(files, new MenuTexts(), stage.Painter, clock);
            page.Open(Desk());
            page.Show(0);
            return page;
        }

        // The desk that a page of an open menu has got.
        private IMenuDesk Desk()
        {
            if (!stage.Menu.IsOpen)
            {
                stage.Line("mainmenu");
            }

            return stage.Main[3].Desk;
        }

        private void Frames(CreditsPage page, int count)
        {
            for (; count > 0; count--)
            {
                clock.Advance(MenuStage.FRAME, true, true);
                page.Frame();
            }
        }

        // The text of each line, its height and its colour.
        private string[] Painted(CreditsPage page) => stage.Painter.Read(page.PaintUnder).Select(one =>
        {
            string[] words = one.Split(new[] { ' ', ',', ':' }, System.StringSplitOptions.RemoveEmptyEntries);
            return $"{words[4]} {words[3]} {string.Join(" ", words.Skip(5))}";
        }).ToArray();
    }
}

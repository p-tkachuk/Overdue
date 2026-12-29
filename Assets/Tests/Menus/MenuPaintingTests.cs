using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What is painted when, and what the bars look like (sections 2 and 8).</summary>
    public sealed class MenuPaintingTests
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        [Test]
        public void AllIsPaintedFromTheBackToTheFront()
        {
            var stage = MenuStage.Shown();
            stage.Asked.Numbers["usefancy2dgraphics"] = 1f;
            stage.Main[0].Desk.Say("Done.", 1f);

            string[] painted = stage.Paint()
                .Where(one => !one.StartsWith("fs_dot") && !one.StartsWith("fs_nub")).ToArray();

            Assert.That(painted, Is.EqualTo(new[]
            {
                "fill -20000,-20000 20000,20000: 0 0 0 255",
                "gameflow/joeyproc/iform_menu.atd 0,0 size 640,480",
                "fs_top 2,29",
                "fs_fatface 2,139",
                "fill 300,0 300,1: 255 255 255 255",
                "fill 80,0 80,1: 255 255 255 255",
                "control Fatima 58,43",
                "control one 250,3 dim",
                "control two 58,75",
                "control three 58,91",
                "control four 58,107",
                "control ExitMenu 58,123",
                "control users a 80,300",
                "control users b 80,330",
                "control one a 300,200",
                "control one b 300,230",
                "fs_botumparts 11,252",
                "fill 300,0 300,2: 255 255 255 255",
                "fill 80,0 80,2: 255 255 255 255",
                "help _standardthin Done. (255 255 0 255)",
            }));
        }

        [Test]
        public void OnlyTheBackGoesToAllSidesOfTheWindow()
        {
            var stage = MenuStage.Shown();
            stage.Asked.Numbers["usefancy2dgraphics"] = 1f;
            var painted = new List<Cutout>();
            stage.Menu.Paint(painted);

            Assert.That(painted[1].Sides, Is.EqualTo(WindowSides.All));
            Assert.That(painted.Where((_, at) => at != 1).Select(one => one.Sides), Is.All.EqualTo(WindowSides.None));
        }

        [Test]
        public void WithoutFancyPicturesTheBackIsBlack()
        {
            var stage = MenuStage.Shown();

            Assert.That(stage.Paint(), Has.None.Contains("iform_menu"));
        }

        [Test]
        public void TheWayLiesUnderTheRestOfTheFrame()
        {
            var stage = MenuStage.Shown();

            string[] painted = stage.Paint();

            Assert.That(painted[1], Is.EqualTo("fs_dothor 58,66 cut 16,16"));
            Assert.That(painted[20], Is.EqualTo("fs_top 2,29"));
        }

        [Test]
        public void APageThatIsNotShownPaintsNothing()
        {
            var stage = MenuStage.Shown();
            stage.Press("PGDN");
            stage.Frames(1);

            Assert.That(stage.Paint(), Has.None.StartsWith("fill 300"));
        }

        [Test]
        public void APageCanHideTheFootUntilAnotherIsShown()
        {
            var stage = MenuStage.Shown();
            stage.Main[1].HidesFoot = true;

            stage.Press("PGDN");
            stage.Frames(17 + 17);
            Assert.That(stage.Paint(), Does.Contain("fs_botumparts 11,252"));
            stage.Frames(1);
            Assert.That(stage.Paint(), Does.Not.Contain("fs_botumparts 11,252"));
            stage.Press("PGDN");
            stage.Frames(18 + 18);
            Assert.That(stage.Paint(), Does.Not.Contain("fs_botumparts 11,252"));
            stage.Frames(1);
            Assert.That(stage.Paint(), Does.Contain("fs_botumparts 11,252"));
        }

        [Test]
        public void AMenuThatOpensAnewHasItsFoot()
        {
            var stage = new MenuStage();
            stage.Main[0].HidesFoot = true;
            stage.Line("mainmenu");
            stage.Arrive();
            stage.Press("ESCAPE");
            stage.Arrive();

            stage.Line("mainmenu");

            Assert.That(stage.Paint(), Does.Contain("fs_botumparts 11,252"));
        }

        [Test]
        public void TheBarsHaveTheirLook()
        {
            var stage = MenuStage.Shown();

            foreach (string text in new[] { "Fatima", "one", "ExitMenu" })
            {
                PushButton bar = stage.Bar(text);
                Assert.That(new[] { bar.Width, bar.Height }, Is.EqualTo(new[] { 97, 16 }));
                var look = new[] { bar.Font, bar.Picture, bar.BrightPicture, bar.PressedPicture, bar.DimPicture };
                Assert.That(look, Is.EqualTo(new[]
                {
                    "_standardthin", FOLDER + "fs_bar.tga", FOLDER + "fs_barmo.tga", FOLDER + "fs_barhi.tga",
                    FOLDER + "fs_bardk.tga",
                }));
            }
        }

        [Test]
        public void TheListsOfAllPagesHaveTheMenusScrollBars()
        {
            BarLook bars = new MenuStage(false).Board.Bars;

            Assert.That(
                new[]
                {
                    bars.Slider, bars.SliderLit, bars.UpperArrow, bars.UpperArrowLit, bars.UpperArrowPressed,
                    bars.LowerArrow, bars.LowerArrowLit, bars.LowerArrowPressed, bars.Frame,
                },
                Is.EqualTo(new[]
                {
                    "fs_slidey1", "fs_slidey1hi", "fs_upar", "fs_uparmo", "fs_uparhi", "fs_dwnar", "fs_dwnarmo",
                    "fs_dwnarhi", "fs_border",
                }.Select(name => FOLDER + name + ".tga")));
        }
    }
}

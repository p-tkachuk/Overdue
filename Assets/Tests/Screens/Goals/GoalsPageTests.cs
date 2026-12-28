using NUnit.Framework;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The page of the goals as it opens: its controls, the areas, and what it says at first.</summary>
    [TestFixture]
    public sealed class GoalsPageTests
    {
        private const int KRAPTON = 7;

        private GoalsStage stage;

        [SetUp]
        public void SetUp() => stage = new GoalsStage().Fill();

        [Test]
        public void TheBoardGetsThemInTheOrderOfTheTable()
        {
            stage.Open();
            Assert.That(
                stage.Board.Controls,
                Is.EqualTo(new Control[] { stage.Goals, stage.Information, stage.Areas, stage.Button }));
        }

        [Test]
        public void WhatTheFrameAsks()
        {
            stage.Open();

            Assert.That((stage.Page.Name, stage.Page.Help), Is.EqualTo(("Goals", "ViewQuestsAndInformation")));
            Assert.That(
                (stage.Page.CanOpen, stage.Page.HidesFoot, stage.Page.LetsPass), Is.EqualTo((true, false, false)));
            Assert.That(stage.Page.MayLeave(true, () => { }), Is.True);
            Assert.That(stage.Page.First, Is.SameAs(stage.Areas));
            Assert.That(stage.Page.Last, Is.SameAs(stage.Information));
        }

        [Test]
        public void TheControls()
        {
            stage.Open();

            Assert.That(Of(stage.Goals), Is.EqualTo("410,187 _anoxthin 0 240 255"));
            Assert.That(Of(stage.Information), Is.EqualTo("410,153 _anoxthin 0 240 255"));
            foreach (TextBox box in new[] { stage.Goals, stage.Information })
            {
                Assert.That(
                    (box.HasFrame, box.HasHangingLines, box.LineHeight, box.Margin), Is.EqualTo((false, true, 17, 34)));
            }

            ListBox areas = stage.Areas;
            Assert.That(Of(areas), Is.EqualTo("140,169 _anox10 0 240 255"));
            Assert.That((areas.RowHeight, areas.Frame, areas.Help), Is.EqualTo((13, (string)null, "SelectAreaHelp")));
            PushButton button = stage.Button;
            Assert.That((button.Width, button.Height, button.IsStretched, button.HasBack, button.Text),
                Is.EqualTo((16, 16, false, true, string.Empty)));
            Assert.That(button.Picture, Is.EqualTo("graphics/interface/fatstat/fs_minus.tga"));
        }

        [Test]
        public void TabLeadsFromTheListToTheInformation()
        {
            stage.Open();

            Control[] all = { stage.Areas, stage.Button, stage.Goals, stage.Information };
            for (int at = 0; at < all.Length; at++)
            {
                Ways ways = all[at].Ways;
                Assert.That(ways.Before, Is.SameAs(at == 0 ? null : all[at - 1]), $"before {at}");
                Assert.That(ways.Next, Is.SameAs(at == all.Length - 1 ? null : all[at + 1]), $"next of {at}");
                Assert.That((ways.Left, ways.Right, ways.Up, ways.Down), Is.EqualTo(((Control)null, (Control)null,
                    (Control)null, (Control)null)));
            }
        }

        [Test]
        public void TheAreasInUseAreInTheList()
        {
            stage.Give("a part", "limbus").IsDone = true;
            stage.Give("elsewhere", "Votowne");
            stage.Give("general", "general");
            stage.Give("without", null);
            stage.Desk.Story.Quests.All.Add(new Overdue.Stories.Quest("without a record"));
            stage.Desk.Story.Variables.Set("current_planet", 2);

            stage.Open();

            Assert.That(stage.Rows, Is.EqualTo(new[]
            {
                "AllAreas", "CurrentArea", "Sender Station", "Sunder", "Krapton", "Limbus",
            }));
            Assert.That(stage.Areas.Chosen, Is.EqualTo(0));
        }

        [TestCase(1, "Anachronox", "_anox")]
        [TestCase(2, "Sender Station", "_ss")]
        [TestCase(3, "Sunder", "_sunder")]
        [TestCase(4, "Democratus", "_demo")]
        [TestCase(5, "Verilent Hive", "_hive")]
        [TestCase(6.9, "Hephaestus", "_heph")]
        [TestCase(7, "Krapton", "_krapton")]
        [TestCase(8, "Whitendon", "_whit")]
        [TestCase(20, "Commiteon", "_comm")]
        [TestCase(21, "Doren", "_doren")]
        [TestCase(22, "Tensil", "_tensil")]
        [TestCase(23, "Ballotine", "_ballotine")]
        [TestCase(9, "Limbus", "_limbus")]
        public void EachAreaHasANumberAndAFile(double number, string name, string end)
        {
            stage = new GoalsStage();
            stage.Desk.Story.Variables.Set("current_planet", number);
            stage.Open();
            Assert.That(stage.Rows, Is.EqualTo(new[] { "AllAreas", "CurrentArea", name }));

            stage.Choose(2);
            string own = $"about {end} QuestsFor({name}) InformationFor({name})";
            Assert.That($"{stage.Information.Lines[0]} {stage.Goals.Help} {stage.Information.Help}", Is.EqualTo(own));

            stage.Choose(0);
            stage.Choose(1);
            Assert.That(
                $"{stage.Information.Lines[0]} {stage.Goals.Help} {stage.Information.Help}", Is.EqualTo(own),
                "by the row of the current area");
        }

        [TestCase(0)]
        [TestCase(10)]
        [TestCase(19)]
        [TestCase(24)]
        [TestCase(-1)]
        public void OtherNumbersAreNoArea(double number)
        {
            stage = new GoalsStage();
            stage.Desk.Story.Variables.Set("current_planet", number);

            stage.Open();

            Assert.That(stage.Rows, Is.EqualTo(new[] { "AllAreas", "CurrentArea" }));
        }

        [Test]
        public void AtFirstItShowsAllOfEverything()
        {
            stage.Open();

            Assert.That(stage.Goals.Lines, Is.EqualTo(new[]
            {
                " @ Live", "//-", " @ Find a key", "   @ Ask Bo", "     @ Find Bo", "     @ Wake Bo", "   @ Dig", "//-",
                " @ Eat", "   @ Cook",
            }));
            Assert.That(stage.Information.Lines, Is.EqualTo(new[] { "about 0" }));
            Assert.That(stage.Looks, Is.EqualTo(
                "QuestsFor(AllAreas) InformationFor(AllAreas) fs_minus.tga ViewQuestOverview"));
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }

        [Test]
        public void WhatHeDidStaysUntilTheMenuOpensAgain()
        {
            stage.Open();
            stage.Choose(2);
            (stage.Goals.Top, stage.Areas.Top) = (3, 1);

            stage.Page.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);
            stage.Page.Show(1);
            Assert.That((stage.Areas.Chosen, stage.Areas.Top, stage.Goals.Top), Is.EqualTo((2, 1, 3)));
            Assert.That(stage.Goals.Help, Is.EqualTo("QuestsFor(Sunder)"));

            stage.OpenAgain();
            Assert.That((stage.Areas.Chosen, stage.Areas.Top, stage.Goals.Top), Is.EqualTo((0, 0, 0)));
            Assert.That(stage.Board.Controls, Has.Count.EqualTo(4));
            Assert.That(stage.Rows, Has.Length.EqualTo(4));
            Assert.That(stage.Goals.Help, Is.EqualTo("QuestsFor(AllAreas)"));
        }

        [Test]
        public void AFileIsReadWithoutItsLastByte()
        {
            stage.Tell("_krapton", "Se\u00F1or\r\n@ A \u0093word\u0094\r\n");
            stage.Tell("_sunder", string.Empty);
            stage.Give("limbo", "Limbus");
            stage.Files.All.Remove("gameflow/fatima/glossary_limbus.txt");
            stage.Open();

            stage.Choose(KRAPTON - 4);
            Assert.That(stage.Information.Lines, Is.EqualTo(new[] { "Se\u00F1or\r\n@ A \u0093word\u0094\r" }));

            stage.Choose(2);
            Assert.That(stage.Information.Lines, Is.Empty, "the file is empty");
            stage.Choose(0);
            Assert.That(stage.Information.Lines, Has.Count.EqualTo(1));
            stage.Choose(4);
            Assert.That(stage.Information.Lines, Is.Empty, "there is no file");
        }

        private static string Of(Control control)
        {
            var color = (control as TextBox)?.TextColor ?? (control as RowList)?.TextColor ?? default;
            color *= byte.MaxValue;
            return $"{control.Width},{control.Height} {control.Font} {color.X:0} {color.Y:0} {color.Z:0}";
        }
    }
}

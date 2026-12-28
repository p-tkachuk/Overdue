using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is on the page as the menu opens, and which device comes first.</summary>
    [TestFixture]
    public sealed class BenchOpeningTests
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void TheBarSaysWhetherThereIsABench()
        {
            stage.Page.Open(stage.Desk);
            Assert.That((stage.Page.Name, stage.Page.Help, stage.Page.CanOpen, stage.Page.HidesFoot),
                Is.EqualTo(("Elementor", "WorkWithElementorDevices", true, true)));

            stage.Desk.Story.Variables.Set("elementor_active", 0);
            Assert.That((stage.Page.Name, stage.Page.CanOpen), Is.EqualTo(("Elementor", true)), "until it opens again");

            stage.Page.Open(stage.Desk);
            Assert.That((stage.Page.Name, stage.Page.Help, stage.Page.CanOpen),
                Is.EqualTo(("ElementorUnknown", "WorkWithElementorDevices", false)));
        }

        [Test]
        public void WithoutADeviceItIsShut()
        {
            stage.Rules.Devices.Clear();
            stage.Page.Open(stage.Desk);

            Assert.That((stage.Page.Name, stage.Page.CanOpen), Is.EqualTo(("Elementor", false)));
        }

        [Test]
        public void HeLeavesWheneverHeWants()
        {
            stage.Open();

            Assert.That(stage.Page.MayLeave(true, () => Assert.Fail()), Is.True);
            Assert.That(stage.Page.LetsPass, Is.False);
        }

        [Test]
        public void ThereAreButtonsAndAField()
        {
            stage.Open();

            Assert.That(Looks(stage.ClearButton), Is.EqualTo("96x16 fs_bar fs_barmo fs_bardk fs_barhi"));
            Assert.That(Looks(stage.NextArrow), Is.EqualTo("16x16 fs_rtar fs_rtarmo fs_rtar fs_rtarhi"));
            Assert.That(Looks(stage.PreviousArrow), Is.EqualTo("16x16 fs_lftar fs_lftarmo fs_lftar fs_lftarhi"));
            Assert.That(Looks(stage.Leaf),
                Is.EqualTo("32x32 fs_leaf fs_leaf_bright fs_leaf_dim fs_leaf_depressed"));
            Assert.That(Looks(stage.Bin),
                Is.EqualTo("32x32 fs_bugtrash fs_bugtrash_bright fs_bugtrash_dim fs_bugtrash_depressed"));
            Assert.That((stage.ClearButton.Text, stage.ClearButton.Font), Is.EqualTo(("ClearHost", "_standardthin")));
            EditField field = stage.Field;
            Assert.That((field.Width, field.Height, field.Font, field.MostLetters),
                Is.EqualTo((161, 16, "_standardthin", 64)));
            Assert.That(new Control[] { field, stage.ClearButton, stage.NextArrow, stage.PreviousArrow }
                .Select(one => one.Help), Is.EqualTo(new[]
                {
                    "NameTheCurrentHost", "RemoveAllBugsFromThisHost", "NextHostHelp", "PreviousHostHelp",
                }));
        }

        [Test]
        public void TheBoxHasNineRowsOfEight()
        {
            stage.Open();

            for (int row = 0; row < 9; row++)
            {
                for (int column = 0; column < 8; column++)
                {
                    BenchSpot place = BenchSpot.InBox(row == 8 ? Bug.WILD : row, column);
                    Assert.That(stage.Bench.CornerOf(place),
                        Is.EqualTo(new Vector2(175 + 32 * column, 160 + 32 * row)), place.ToString());
                    Assert.That(Looks((PushButton)stage.ControlAt(place)), Is.EqualTo(
                        "32x32 fs_box_button fs_box_button_bright fs_box_button_dim fs_box_button_depressed"));
                }
            }
        }

        [Test]
        public void SeatsAreUnseen()
        {
            stage.Open();

            Vector2[] nodes = Enumerable.Range(0, 7)
                .Select(node => stage.Bench.CornerOf(BenchSpot.On(Seat.OnNode(node)))).ToArray();
            Assert.That(nodes, Is.EqualTo(new[]
            {
                new Vector2(528, 108), new Vector2(551, 162), new Vector2(503, 162), new Vector2(478, 108),
                new Vector2(503, 61), new Vector2(551, 61), new Vector2(577, 108),
            }));
            Assert.That(OpenSlots(), Is.EqualTo("528,205 512,238 544,238 490,271 528,271 566,271"));
            PushButton[] seats = stage.Board.Controls.OfType<PushButton>().Where(one => one.IsUnseen).ToArray();
            Assert.That(seats.Count(one => !one.IsHidden), Is.EqualTo(7 + 6));
            Assert.That(seats.All(one => one.Width == 32 && one.Height == 32), Is.True);

            stage.Click(stage.NextArrow);
            Assert.That(OpenSlots(), Is.EqualTo("528,205"));
            stage.Click(stage.NextArrow);
            Assert.That(OpenSlots(), Is.EqualTo("528,205 512,238 544,238 490,271 528,271 566,271"));
        }

        [Test]
        public void PlacesThatTouchShareAPixel()
        {
            BoxedBug first = stage.Add(0, Nodes.None), second = stage.Add(0, Nodes.Red);
            BoxedBug below = stage.Add(1, Nodes.None);
            stage.Open();

            stage.PointAt(new Vector2(207, 170));
            Assert.That(stage.Bench.Chosen, Is.SameAs(first), "the one at the left has it");
            stage.PointAt(new Vector2(208, 170));
            Assert.That(stage.Bench.Chosen, Is.SameAs(second));
            stage.PointAt(new Vector2(190, 193));
            Assert.That(stage.Bench.Chosen, Is.SameAs(below));
            stage.PointAt(new Vector2(190, 192));
            Assert.That(stage.Bench.Chosen, Is.SameAs(first), "the one above has it");
            stage.PointAt(new Vector2(613, 375));
            Assert.That(stage.Board.PointedAt, Is.SameAs(stage.NextArrow));
            stage.PointAt(new Vector2(595, 375));
            Assert.That(stage.Board.PointedAt, Is.SameAs(stage.Field));
            stage.Take(below);
            stage.PointAt(new Vector2(37, 280));
            Assert.That(stage.Board.PointedAt, Is.SameAs(stage.Leaf), "not the bin");
        }

        [Test]
        public void AllGoesWithThePage()
        {
            stage.Open();
            stage.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);

            stage.Show();
            Assert.That(stage.Board.Controls, Has.Count.EqualTo(4 + 72 + 7 + 12 + 2));
        }

        [Test]
        public void TheFirstDeviceWithABugInASlotComesFirst()
        {
            Thing third = stage.Host("Third", 1, 1), fourth = stage.Host("Fourth", 1);
            stage.Add(0, Nodes.None, stage.Small, Seat.OnNode(0));
            stage.Add(1, Nodes.None, third, Seat.InSlot(1, 0));
            stage.Add(2, Nodes.None, fourth, Seat.InSlot(0, 0));
            stage.Open();

            Assert.That(stage.Bench.Device, Is.SameAs(third));
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(1, 0)));
            Assert.That(stage.Field.Text, Is.EqualTo("the Third"));
        }

        [Test]
        public void WithoutAnyBugItIsTheFirst()
        {
            stage.Open();

            Assert.That(stage.Bench.Device, Is.SameAs(stage.Big));
            Assert.That(stage.Bench.Watched, Is.Null);
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That((stage.NextArrow.IsDim, stage.PreviousArrow.IsDim), Is.EqualTo((false, false)));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
        }

        [Test]
        public void SlotsAreLookedThroughColumnByColumn()
        {
            stage.Add(0, Nodes.None, stage.Big, Seat.InSlot(1, 1));
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(2, 0));
            stage.Open();

            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(2, 0)));
        }

        [Test]
        public void OneDeviceNeedsNoArrows()
        {
            stage.Rules.Devices.Remove(stage.Small);
            stage.Open();

            Assert.That((stage.NextArrow.IsDim, stage.PreviousArrow.IsDim), Is.EqualTo((true, true)));
        }

        [Test]
        public void WhatHeDidStaysWhileAnotherPageIsShown()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(1, Nodes.None, stage.Small, Seat.InSlot(0, 0));
            stage.Open();
            stage.Click(stage.NextArrow);
            stage.Rules.Seat(stage.Big, Seat.InSlot(0, 0), other);
            stage.Take(bug);
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Big));

            stage.Hide();
            stage.Host("Late", 1);
            stage.Show();
            stage.PointAt(BenchStage.NOWHERE);
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Big));
            Assert.That(stage.Bin.IsDim, Is.False);
            Assert.That(stage.Bench.Watched, Is.EqualTo(Seat.InSlot(0, 0)), "looked for again");
            stage.Click(stage.PreviousArrow);
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Small), "the list is that of the opening");
        }

        [Test]
        public void ANewMenuBeginsAnew()
        {
            stage.Add(0, Nodes.None, stage.Small, Seat.InSlot(0, 0));
            BoxedBug bug = stage.Add(1, Nodes.None);
            stage.Open();
            stage.Click(stage.NextArrow);
            stage.Take(bug);
            stage.PointAt(BenchSpot.On(Seat.InSlot(0, 0)));
            stage.Press();
            stage.Frame(0.4f);
            double before = stage.Bench.OpenedAt;

            stage.Hide();
            stage.LetGo();
            stage.PointAt(BenchStage.NOWHERE);
            stage.Host("Late", 1);
            stage.Open();
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That((stage.Bench.Filled, stage.Bench.Entered), Is.EqualTo(((Seat?)null, (Seat?)null)));
            Assert.That(stage.Bench.IsFaint, Is.False);
            Assert.That(stage.Bench.OpenedAt, Is.GreaterThan(before));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
            stage.Click(stage.PreviousArrow);
            Assert.That(stage.Field.Text, Is.EqualTo("the Late"));
        }

        private static string Looks(PushButton button)
        {
            string pictures = string.Join(" ", button.Picture, button.BrightPicture, button.DimPicture,
                button.PressedPicture).Replace(FOLDER, string.Empty).Replace(".tga", string.Empty);
            return $"{button.Width}x{button.Height} {pictures}{(button.IsStretched ? " stretched" : string.Empty)}";
        }

        private string OpenSlots() => string.Join(" ", stage.Board.Controls.OfType<PushButton>()
            .Where(one => one.IsUnseen && !one.IsHidden && one.Y > 200).OrderBy(one => one.Y).ThenBy(one => one.X)
            .Select(one => $"{one.X},{one.Y}"));
    }
}

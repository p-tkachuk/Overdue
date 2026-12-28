using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Where the keys lead on the bench, and what they do there.</summary>
    [TestFixture]
    public sealed class BenchWayTests
    {
        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void TabGoesThroughThePage()
        {
            stage.Open();
            Assert.That(Name(stage.Page.First), Is.EqualTo("Box 0, 0"));
            Assert.That(Name(stage.Page.Last), Is.EqualTo("clear"));

            stage.Board.GoTo(stage.Page.First);
            stage.Frame();
            Assert.That(Walk("TAB"), Is.EqualTo("node 0, slot 0, 0, field, previous, next, clear, out"));
            Assert.That(Walk("TAB", HeldKeys.Shift),
                Is.EqualTo("next, previous, field, slot 0, 0, node 0, Box 0, 0, out"));
        }

        [Test]
        public void WithABugInHandTheWayBeginsAtTheBin()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            Assert.That(Name(stage.Page.First), Is.EqualTo("Bin"));
            stage.Board.GoTo(stage.Page.First);
            Assert.That(Walk("TAB"), Is.EqualTo(
                "Leaf, Box 0, 0, node 0, slot 0, 0, field, previous, next, clear, out"));
            stage.Board.GoTo(stage.ControlAt(BenchSpot.InBox(4, 4)));
            Assert.That(Walk("TAB", HeldKeys.Shift), Is.EqualTo("Leaf, Bin, out"));
        }

        [Test]
        public void DimPlacesArePassed()
        {
            BoxedBug full = stage.Add(0, Nodes.All), wild = stage.Add(Bug.WILD, Nodes.Red);
            stage.Rules.Devices.Remove(stage.Small);
            stage.Open();
            stage.Take(full);
            stage.Board.GoTo(stage.Page.First);
            Assert.That(Name(stage.Board.WithKeys), Is.EqualTo("Bin"));
            Assert.That(Walk("TAB"), Is.EqualTo("Box 0, 0, node 0, slot 0, 0, field, clear, out"));

            stage.Click(BenchSpot.InBox(3, 3));
            stage.Take(wild);
            Assert.That(Name(stage.Page.First), Is.EqualTo("Box 0, 0"), "a wild one cannot go into the bin");
        }

        [Test]
        public void ArrowsGoRoundTheBox()
        {
            stage.Open();
            stage.Board.GoTo(stage.ControlAt(BenchSpot.InBox(0, 0)));

            Assert.That(Walk("LEFTARROW", 2), Is.EqualTo("Box 0, 7, Box 0, 6"));
            Assert.That(Walk("UPARROW", 2), Is.EqualTo("Box 15, 6, Box 7, 6"));
            Assert.That(Walk("RIGHTARROW", 2), Is.EqualTo("Box 7, 7, Box 7, 0"));
            Assert.That(Walk("DOWNARROW", 3), Is.EqualTo("Box 15, 0, Box 0, 0, Box 1, 0"));
        }

        [Test]
        public void ArrowsGoBetweenTheNodes()
        {
            stage.Open();

            string[] ways = Enumerable.Range(0, 7).Select(node => string.Concat(
                new[] { "LEFTARROW", "RIGHTARROW", "UPARROW", "DOWNARROW" }.Select(key =>
                {
                    stage.Board.GoTo(stage.ControlAt(Node(node)));
                    return Walk(key, 1).Replace("node ", string.Empty);
                }))).ToArray();
            Assert.That(ways, Is.EqualTo(new[] { "3652", "2465", "6104", "5042", "1523", "4310", "0251" }));
        }

        [Test]
        public void ArrowsGoBetweenTheOpenSlots()
        {
            stage.Open();
            stage.Board.GoTo(stage.ControlAt(Slot(2, 2)));

            Assert.That(Walk("RIGHTARROW", 2), Is.EqualTo("slot 2, 0, slot 2, 1"));
            Assert.That(Walk("LEFTARROW", 2), Is.EqualTo("slot 2, 0, slot 2, 2"));
            Assert.That(Walk("UPARROW", 3), Is.EqualTo("slot 1, 1, slot 0, 0, slot 2, 0"));
            Assert.That(Walk("DOWNARROW", 2), Is.EqualTo("slot 0, 0, slot 1, 0"));

            stage.Board.GoTo(stage.ControlAt(Slot(2, 1)));
            Assert.That(Walk("UPARROW", 1), Is.EqualTo("slot 1, 1"));
        }

        [Test]
        public void ADeviceWithOneRowLeadsNowhereElse()
        {
            stage.Open();
            stage.Click(stage.NextArrow);
            stage.Board.GoTo(stage.ControlAt(Slot(0, 0)));

            Assert.That(Walk("UPARROW", 1), Is.EqualTo("out"));
            Assert.That(Walk("DOWNARROW", 1), Is.EqualTo("out"));
            stage.Click(stage.PreviousArrow);
            stage.Board.GoTo(stage.ControlAt(Slot(0, 0)));
            Assert.That(Walk("DOWNARROW", 1), Is.EqualTo("slot 1, 0"));
        }

        [Test]
        public void ADeviceWithOneRowLeadsToTheBugThatWasChosen()
        {
            BoxedBug first = stage.Add(0, Nodes.None), second = stage.Add(1, Nodes.None);
            stage.Open();
            stage.PointAt(stage.PlaceOf(first));
            stage.Click(stage.NextArrow);
            Assert.That((FromSlot("UPARROW"), FromSlot("DOWNARROW")), Is.EqualTo(("box 0, 0", "box 0, 0")));

            stage.PointAt(stage.PlaceOf(second));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 0, 0"), "to choose is not enough");
            stage.Hide();
            stage.PointAt(BenchStage.NOWHERE);
            stage.Show();
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 0, 0"), "the key has chosen the first again");

            stage.PointAt(stage.PlaceOf(second));
            stage.Click(stage.ClearButton);
            Assert.That(FromSlot("DOWNARROW"), Is.EqualTo("box 1, 0"));
            Assert.That(stage.InHand, Is.EqualTo("none, Bee 1"), "a place like any other");
        }

        [Test]
        public void EveryChangeOfADeviceWithOneRowLeadsAnew()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(1, Nodes.None);
            stage.Open();
            stage.Click(stage.NextArrow);
            stage.Take(bug);
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("out"), "he was in no device");

            stage.Click(Slot(0, 0));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("out"), "nobody is chosen after that");
            stage.Take(other);
            stage.Click(Slot(0, 0));
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 0, 0"), "the one that came out");

            stage.Click(BenchSpot.InBox(5, 5));
            stage.Take(other);
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 1, 0"), "he was in the device");
        }

        [Test]
        public void ANodeTheLeafAndTheBinLeadAnewToo()
        {
            BoxedBug cover = stage.Add(2, Nodes.All, stage.Small, Seat.InSlot(0, 0));
            BoxedBug old = stage.Add(0, Nodes.None, stage.Small, Seat.OnNode(0));
            BoxedBug bug = stage.Add(1, Nodes.None);
            BoxedBug grows = stage.Add(4, Nodes.White), goes = stage.Add(4, Nodes.Yellow);
            stage.Open();
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Small));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("out"));

            stage.Take(bug);
            stage.Click(Node(0));
            Assert.That(stage.Bench.Carried, Is.SameAs(old));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 1, 0"), "the one that was put there");
            stage.Click(BenchSpot.InBox(5, 5));

            stage.Take(grows);
            stage.Click(stage.Leaf);
            stage.Click(stage.Leaf);
            Assert.That(stage.PlaceOf(grows), Is.EqualTo(BenchSpot.InBox(4, 1)));
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 4, 1"), "its new place");
            stage.Click(BenchSpot.InBox(5, 5));

            stage.Take(goes);
            stage.Click(stage.Bin);
            Assert.That(FromSlot("UPARROW"), Is.EqualTo("box 4, 0"), "where it was");
            Assert.That(stage.Rules.On(stage.Small, Seat.InSlot(0, 0)), Is.SameAs(cover));
        }

        [Test]
        public void ArrowsDoNotLeadFromTheOthers()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            foreach (Control control in new Control[]
                { stage.Leaf, stage.Bin, stage.NextArrow, stage.PreviousArrow, stage.ClearButton, stage.Field })
            {
                foreach (string key in new[] { "UPARROW", "DOWNARROW", "LEFTARROW", "RIGHTARROW" })
                {
                    stage.Board.GoTo(control);
                    Assert.That(stage.Page.Press(key, HeldKeys.None), Is.False, Name(control) + key);
                }
            }
        }

        [Test]
        public void HeChoosesWhatTheKeysLeadTo()
        {
            stage.Add(0, Nodes.None);
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(0, 0));
            stage.Open();
            stage.Board.GoTo(stage.ControlAt(BenchSpot.InBox(0, 1)));
            stage.Desk.Say("before", 2f);

            Assert.That(stage.Page.Press("LEFTARROW", HeldKeys.None), Is.True);
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"));
            Assert.That(stage.Desk.Notice, Is.Null);
            Assert.That(stage.Page.Press("TAB", HeldKeys.None), Is.True);
            Assert.That(stage.InHand, Is.EqualTo("none, Ant 1"), "nothing is on the node");
            Assert.That(stage.Page.Press("TAB", HeldKeys.None), Is.True);
            Assert.That(stage.InHand, Is.EqualTo("none, Bee 1"), "a slot too, unlike with the pointer");
            Assert.That(stage.Bench.WithKeys, Is.EqualTo(Slot(0, 0)));
            Assert.That(stage.Machine.Heard(), Is.Empty);

            Assert.That(stage.Page.Press("a", HeldKeys.None), Is.False);
            Assert.That(stage.Page.Press("PGDN", HeldKeys.None), Is.False);
            Assert.That(stage.Page.Press("ESCAPE", HeldKeys.None), Is.False);
        }

        [Test]
        public void EnterDoesWhatAClickDoes()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Board.GoTo(stage.ControlAt(BenchSpot.InBox(0, 1)));
            stage.Key("LEFTARROW");

            Assert.That(stage.Key("ENTER"), Is.True);
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant). 2 | "));
            stage.Key("TAB");
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant). 2 | "), "with a bug in hand nothing is looked at");
            stage.Key("TAB");
            stage.Key("ENTER");
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(0, 0)), Is.SameAs(bug));
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Told, Is.EqualTo("PlacedInHost(Ant) 2 | okay"));
        }

        [Test]
        public void AButtonThatGetsDimLosesTheKeys()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(1, Nodes.All & ~Nodes.Red);
            stage.Open();
            stage.Take(bug);
            stage.Board.GoTo(stage.Bin);
            stage.Board.Offer("ENTER", HeldKeys.None);
            Assert.That(stage.Bin.IsDim, Is.True);
            Assert.That(stage.Board.WithKeys, Is.Null, "at once");

            stage.Take(other);
            stage.Board.GoTo(stage.Leaf);
            stage.Board.Offer("ENTER", HeldKeys.None);
            Assert.That(stage.Leaf.IsDim, Is.True);
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        private static BenchSpot Node(int node) => BenchSpot.On(Seat.OnNode(node));

        private static BenchSpot Slot(int row, int column) => BenchSpot.On(Seat.InSlot(row, column));

        /// <summary>Where a key leads from the first slot. He stays where it led.</summary>
        private string FromSlot(string key)
        {
            stage.Board.GoTo(stage.ControlAt(Slot(0, 0)));
            return stage.Page.Press(key, HeldKeys.None) ? stage.Bench.WithKeys.ToString() : "out";
        }

        /// <summary>The names of the controls to which a key leads one after the other, at most so many.</summary>
        private string Walk(string key, int most) => Walk(key, HeldKeys.None, most);

        private string Walk(string key, HeldKeys held = HeldKeys.None, int most = 20)
        {
            var names = new List<string>();
            while (names.Count < most && names.LastOrDefault() != "out")
            {
                names.Add(stage.Page.Press(key, held) ? Name(stage.Board.WithKeys) : "out");
            }

            return string.Join(", ", names);
        }

        private string Name(Control control)
        {
            if (stage.Bench.WithKeys is BenchSpot place && control == stage.Board.WithKeys)
            {
                return place.ToString().Replace("box", "Box");
            }

            var corner = new Vector2(control.X, control.Y);
            return control == stage.Field ? "field" : control == stage.NextArrow ? "next"
                : control == stage.PreviousArrow ? "previous" : control == stage.ClearButton ? "clear"
                : control == stage.Bin ? "Bin" : control == stage.Leaf ? "Leaf"
                : corner == stage.Bench.CornerOf(BenchSpot.InBox(0, 0)) ? "Box 0, 0" : "another";
        }
    }
}

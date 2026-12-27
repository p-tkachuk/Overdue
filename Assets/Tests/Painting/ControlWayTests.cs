using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Which control a key is for, and where keys lead from one to the next.</summary>
    public sealed class ControlWayTests
    {
        private const string OF_ROWS =
            "UPARROW DOWNARROW MWHEELUP MWHEELDOWN PGUP PGDN KP_PGUP KP_PGDN HOME END";

        private const string OF_SLIDERS = "+ = KP_PLUS RIGHTARROW - KP_MINUS LEFTARROW";

        // One of each that means something somewhere, and some that never do.
        private const string ALL =
            OF_ROWS + " " + OF_SLIDERS + " ENTER ESCAPE TAB a 0 5 9 BACKSPACE DEL KP_DEL KP_HOME KP_END INS KP_INS F1 "
            + "SPACE MOUSE1 KP_ENTER";

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void AButtonGoesByEnterAlone() => AssertOffers(stage.Button("a", 0, 0, 50, 20), "ENTER");

        [Test]
        public void ABoxAndAListGoByTheKeysThatScroll()
        {
            AssertOffers(stage.Box(20), OF_ROWS);
            AssertOffers(stage.ListBox(20), OF_ROWS);
            AssertOffers(stage.Pick(20), OF_ROWS + " ENTER");
        }

        [Test]
        public void AFieldGoesByAllButTheKeysThatLeadFromIt()
        {
            string[] others = { "TAB", "UPARROW", "DOWNARROW", "PGUP", "PGDN", "KP_PGUP", "KP_PGDN" };
            AssertOffers(stage.Field("abc"), string.Join(" ", ALL.Split(' ').Except(others)));
        }

        [Test]
        public void ASliderGoesByItsOwn()
        {
            NumberSlider slider = stage.Slider(40f);
            AssertOffers(slider, OF_SLIDERS);
            AssertOffers(slider, OF_SLIDERS + " 0 5 9", HeldKeys.Control);
            slider.TakesDigits = true;
            AssertOffers(slider, OF_SLIDERS + " 0 5 9");
        }

        [Test]
        public void WhatIsOfferedIsDone()
        {
            Assert.That(stage.Board.Offer("ENTER", HeldKeys.None), Is.False, "nobody has the keys");
            stage.Board.WithKeys = stage.Button("a", 0, 0, 50, 20);
            Assert.That(stage.Board.Offer("ENTER", HeldKeys.None), Is.True);
            Assert.That(stage.Taken(), Is.EqualTo("a clicked"));
            PickList list = stage.Pick(9);
            stage.Board.WithKeys = list;
            stage.Board.Offer("DOWNARROW", HeldKeys.None);
            Assert.That(stage.Taken(), Is.EqualTo("list chose 0"));
            Assert.That(stage.Board.Offer("UPARROW", HeldKeys.None), Is.True, "nothing comes of it");
            Assert.That(stage.Taken(), Is.Empty);
            stage.Board.WithKeys = stage.Slider(40f);
            stage.Board.Offer("RIGHTARROW", HeldKeys.Control);
            Assert.That(stage.Taken(), Is.EqualTo("changed 41, settled 41"));
            stage.Board.WithKeys = stage.Field("abc");
            stage.Board.Offer("ESCAPE", HeldKeys.None);
            Assert.That(stage.Taken(), Is.EqualTo("finished abc"));
        }

        [TestCase("TAB", HeldKeys.None, "next")]
        [TestCase("TAB", HeldKeys.Control, "next")]
        [TestCase("TAB", HeldKeys.Shift, "before")]
        [TestCase("LEFTARROW", HeldKeys.None, "left")]
        [TestCase("RIGHTARROW", HeldKeys.Shift, "right")]
        [TestCase("UPARROW", HeldKeys.None, "up")]
        [TestCase("DOWNARROW", HeldKeys.None, "down")]
        [TestCase("ENTER", HeldKeys.None, null)]
        [TestCase("PGDN", HeldKeys.None, null)]
        [TestCase("a", HeldKeys.None, null)]
        public void EachKeyHasItsWay(string key, HeldKeys held, string expected)
        {
            PushButton start = Named("start", 0);
            start.Ways = new Ways
            {
                Next = Named("next", 1), Before = Named("before", 2), Left = Named("left", 3),
                Right = Named("right", 4), Up = Named("up", 5), Down = Named("down", 6),
            };
            Assert.That(stage.Board.Walk(key, held), Is.False, "nobody has the keys");
            stage.Board.WithKeys = start;
            Assert.That(stage.Board.Walk(key, held), Is.EqualTo(expected != null));
            Assert.That(NameWithKeys(), Is.EqualTo(expected ?? "start"));
            Assert.That(stage.Called, Has.Count.EqualTo(expected == null ? 0 : 1));
        }

        [Test]
        public void ThePointerGoesAlong()
        {
            PushButton start = Named("start", 0);
            start.Ways = new Ways { Down = Named("down", 3) };
            stage.Board.WithKeys = start;
            stage.Board.Walk("DOWNARROW", HeldKeys.None);
            Assert.That(stage.Taken(), Is.EqualTo("pointer to 15 95"));
            stage.Frame();
            Assert.That(stage.Board.PointedAt, Is.EqualTo(stage.Board.WithKeys));
        }

        // In each case the second and the third cannot be used.
        [TestCase("dim")]
        [TestCase("hidden")]
        [TestCase("never")]
        [TestCase("away")]
        [TestCase("bar")]
        public void WhatCannotBeUsedIsPassedOver(string why)
        {
            PushButton first = Named("first", 0);
            Control second = why == "bar" ? new ProgressBar(0, 30) : (Control)Named("second", 1);
            PushButton third = Named("third", 2);
            stage.Board.Add(second);
            foreach (Control one in new[] { second, third })
            {
                one.IsDim = why == "dim" || (why == "bar" && one == third);
                one.IsHidden = why == "hidden";
                one.NeverHasKeys = why == "never";
                if (why == "away")
                {
                    stage.Board.Remove(one);
                }
            }

            first.Ways = new Ways { Down = second, Up = third };
            second.Ways = new Ways { Down = third, Up = first };
            third.Ways = new Ways { Down = Named("fourth", 3), Up = second, Next = first };
            stage.Board.WithKeys = first;
            Assert.That(stage.Board.Walk("DOWNARROW", HeldKeys.None), Is.True);
            Assert.That(NameWithKeys(), Is.EqualTo("fourth"));

            // Up from the first one comes back to it.
            stage.Board.WithKeys = first;
            stage.Called.Clear();
            Assert.That(stage.Board.Walk("UPARROW", HeldKeys.None), Is.False);
            Assert.That(NameWithKeys(), Is.EqualTo("first"));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void AWalkThatGoesRoundOrEndsLeadsNowhere()
        {
            PushButton first = Named("first", 0), second = Named("second", 1), third = Named("third", 2);
            second.IsDim = third.IsDim = true;
            first.Ways = new Ways { Down = second, Left = first, Right = second };
            second.Ways = new Ways { Down = third };
            third.Ways = new Ways { Down = second };
            stage.Board.WithKeys = first;
            Assert.That(stage.Board.Walk("DOWNARROW", HeldKeys.None), Is.False, "from the second to the third and back");
            Assert.That(stage.Board.Walk("LEFTARROW", HeldKeys.None), Is.False, "to itself");
            Assert.That(stage.Board.Walk("RIGHTARROW", HeldKeys.None), Is.False, "to a dim one without a way on");
            first.Ways = null;
            Assert.That(stage.Board.Walk("DOWNARROW", HeldKeys.None), Is.False, "without ways");
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void AnArrowWorksInTheNewControlToo()
        {
            PushButton start = Named("start", 0);
            TextBox box = stage.Box(20);
            ListBox list = stage.ListBox(9);
            EditField field = stage.Field("abc");
            NumberSlider slider = stage.Slider(40f);
            field.Mark = 2;
            start.Ways = new Ways { Down = box, Up = list, Left = field, Right = slider, Next = list };

            WalkFrom(start, "DOWNARROW");
            Assert.That(box.Top, Is.EqualTo(1));
            WalkFrom(start, "UPARROW");
            Assert.That(list.Chosen, Is.LessThan(0), "no row is before none");
            list.Chosen = 3;
            WalkFrom(start, "UPARROW");
            Assert.That(list.Chosen, Is.EqualTo(2));
            WalkFrom(start, "TAB");
            Assert.That(list.Chosen, Is.EqualTo(2));
            WalkFrom(start, "LEFTARROW");
            Assert.That(field.Mark, Is.EqualTo(1));
            stage.Taken();
            WalkFrom(start, "RIGHTARROW");
            Assert.That(slider.Bar.Value, Is.EqualTo(40f));
            Assert.That(stage.Taken(), Is.EqualTo("finished abc, pointer to 105 55"));
        }

        [Test]
        public void AFieldThatIsLeftCanTakeTheKeysBack()
        {
            EditField field = stage.Field("abc");
            TextBox box = stage.Box(20);
            field.Ways = new Ways { Down = box };
            field.Finished = () => stage.Board.WithKeys = field;
            stage.Board.WithKeys = field;
            Assert.That(stage.Board.Walk("DOWNARROW", HeldKeys.None), Is.True);
            Assert.That(stage.Board.WithKeys, Is.EqualTo(field));
            Assert.That(box.Top, Is.Zero);
            Assert.That(stage.Taken(), Is.Empty, "the pointer stays");
        }

        [Test]
        public void GoingToOneGivesItTheKeysAndThePointer()
        {
            PushButton first = Named("first", 0), second = Named("second", 1);
            second.IsDim = true;
            stage.Board.GoTo(first);
            Assert.That(NameWithKeys(), Is.EqualTo("first"));
            stage.Board.GoTo(second);
            Assert.That(NameWithKeys(), Is.EqualTo("second"), "a dim one can have them");
            Assert.That(stage.Taken(), Is.EqualTo("pointer to 15 5, pointer to 15 35"));

            stage.Board.GoTo(second);
            Assert.That(stage.Taken(), Is.EqualTo("pointer to 15 35"), "also when it has the keys");

            first.NeverHasKeys = true;
            stage.Board.GoTo(first);
            stage.Board.GoTo(null);
            stage.Board.GoTo(new PushButton(5, 5));
            Assert.That(NameWithKeys(), Is.EqualTo("second"));
            Assert.That(stage.Taken(), Is.Empty);
        }

        private void AssertOffers(Control control, string expected, HeldKeys held = HeldKeys.None)
        {
            var taken = ALL.Split(' ').Where(key =>
            {
                stage.Board.WithKeys = control;
                return stage.Board.Offer(key, held);
            });
            Assert.That(taken.OrderBy(key => key), Is.EqualTo(expected.Split(' ').OrderBy(key => key)));
        }

        private void WalkFrom(Control start, string key)
        {
            stage.Board.WithKeys = start;
            Assert.That(stage.Board.Walk(key, HeldKeys.None), Is.True);
        }

        private string NameWithKeys() => ((PushButton)stage.Board.WithKeys).Text;

        // One below the other.
        private PushButton Named(string name, int place)
        {
            PushButton button = stage.Button(name, 10, 30 * place, 100, 20);
            button.Text = name;
            return button;
        }
    }
}

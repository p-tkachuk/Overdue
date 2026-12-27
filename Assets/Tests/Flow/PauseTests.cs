using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Asking;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The pause of the whole game: how it begins and ends, which keys are for it, and what is seen.</summary>
    public sealed class PauseTests
    {
        private const string PAUSED = "graphics/menu/pause.tga 256,224 white";
        private const string ASKED = PAUSED + "; graphics/menu/pressenter.tga 256,256 white";

        private PausePainter painter;
        private PauseCommand console;
        private bool hasMenu;
        private int quits;
        private Pause pause;

        [SetUp]
        public void Make()
        {
            painter = new PausePainter();
            console = new PauseCommand();
            hasMenu = false;
            quits = 0;
            pause = new Pause(painter, console, () => hasMenu, () => quits++);
        }

        [Test]
        public void AtFirstThereIsNoneAndNoKeyIsForIt()
        {
            Assert.That((pause.IsOn, Seen()), Is.EqualTo((false, string.Empty)));
            Assert.That(new[] { "ENTER", "KP_ENTER", "ESCAPE", "PAUSE", "A" }.Any(key => Press(key)), Is.False);
            Assert.That((pause.IsOn, quits), Is.EqualTo((false, 0)));
        }

        [Test]
        public void TheCommandBeginsAndEndsOneThatLeavesTheKeysAlone()
        {
            console.Pause();
            Assert.That((pause.IsOn, Seen()), Is.EqualTo((true, PAUSED)));
            Assert.That(new[] { "ENTER", "ESCAPE", "PAUSE" }.Any(key => Press(key)), Is.False);
            Assert.That((pause.IsOn, quits), Is.EqualTo((true, 0)));

            console.Pause();

            Assert.That((pause.IsOn, Seen()), Is.EqualTo((false, string.Empty)));
        }

        [TestCase("F10")]
        [TestCase("ESCAPE")]
        [TestCase("PAUSE")]
        [TestCase("MOUSE1")]
        public void AnyKeyEndsOneThatAsks(string key)
        {
            Assert.That(Press("F10"));
            Assert.That((pause.IsOn, Seen()), Is.EqualTo((true, ASKED)));

            Assert.That(Press(key), "It is for nobody else.");

            Assert.That((pause.IsOn, Seen(), quits), Is.EqualTo((false, string.Empty, 0)));
            Assert.That(Press("ENTER"), Is.False);
        }

        [TestCase("ENTER")]
        [TestCase("KP_ENTER")]
        public void EnterEndsTheProgramWhenItAsks(string key)
        {
            Press("F10");
            Assert.That(Press(key));
            Assert.That((quits, pause.IsOn), Is.EqualTo((1, true)));
            Assert.That(pause.Press(key, HeldKeys.Shift), "Whatever else is held.");
            Assert.That((quits, Seen()), Is.EqualTo((2, ASKED)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void F10WithShiftEndsTheProgramAtOnce(bool withMenu)
        {
            hasMenu = withMenu;
            Assert.That(pause.Press("F10", HeldKeys.Shift));
            Assert.That(pause.Press("F10", HeldKeys.Shift | HeldKeys.Control));
            Assert.That((quits, pause.IsOn), Is.EqualTo((2, false)));
        }

        [Test]
        public void F10WithShiftLeavesAPauseAsItIs()
        {
            console.Pause();
            Assert.That(pause.Press("F10", HeldKeys.Shift));
            Assert.That((quits, Seen()), Is.EqualTo((1, PAUSED)));
        }

        [Test]
        public void ControlChangesNothing()
        {
            Assert.That(pause.Press("F10", HeldKeys.Control));
            Assert.That((quits, Seen()), Is.EqualTo((0, ASKED)));
        }

        [Test]
        public void F10EndsOneOfTheCommandAndTheCommandEndsOneOfF10()
        {
            console.Pause();
            Assert.That(Press("F10"));
            Assert.That(pause.IsOn, Is.False);

            Press("F10");
            console.Pause();
            Assert.That(pause.IsOn, Is.False);

            console.Pause();
            Assert.That(Seen(), Is.EqualTo(PAUSED), "The next one does not ask.");
        }

        [Test]
        public void UnderAMenuF10DoesNothingAndIsForNobodyElse()
        {
            hasMenu = true;
            Assert.That(Press("F10"));
            Assert.That(pause.IsOn, Is.False);

            console.Pause();
            Assert.That(Press("F10"));
            Assert.That((pause.IsOn, Press("ESCAPE")), Is.EqualTo((true, false)));
        }

        [Test]
        public void OneThatAsksWaitsUnderAMenu()
        {
            Press("F10");
            hasMenu = true;
            Assert.That((pause.IsOn, Seen()), Is.EqualTo((true, string.Empty)));
            Assert.That(Press("ESCAPE"));
            Assert.That(pause.IsOn);
            Assert.That(Press("ENTER"));
            Assert.That(quits, Is.EqualTo(1));

            hasMenu = false;

            Assert.That(Seen(), Is.EqualTo(ASKED));
        }

        [Test]
        public void AnotherLevelEndsEither()
        {
            pause.End();
            Assert.That(pause.IsOn, Is.False);
            console.Pause();
            pause.End();
            Assert.That(pause.IsOn, Is.False);

            Press("F10");
            pause.End();
            Assert.That((pause.IsOn, Press("ENTER"), quits), Is.EqualTo((false, false, 0)));
            console.Pause();
            Assert.That(Seen(), Is.EqualTo(PAUSED));
        }

        [Test]
        public void APictureThatIsNotThereLeavesTheOther()
        {
            painter.Missing = "graphics/menu/pause.tga";
            Press("F10");
            Assert.That(Seen(), Is.EqualTo("graphics/menu/pressenter.tga 256,256 white"));
        }

        private bool Press(string key) => pause.Press(key, HeldKeys.None);

        private string Seen()
        {
            painter.Painted.Clear();
            painter.List = new List<Cutout>();
            pause.Paint(painter.List);
            return string.Join("; ", painter.Painted);
        }

        private sealed class PauseCommand : ICommands
        {
            private Action<ICall> command;

            public void Pause() => command(null);

            public void Add(string name, Action<ICall> added)
            {
                Assert.That((name.ToLowerInvariant(), command), Is.EqualTo(("pause", (Action<ICall>)null)));
                command = added;
            }

            public bool Has(string name) => throw new NotSupportedException();

            public bool Run(ICall call) => throw new NotSupportedException();
        }

        private sealed class PausePainter : IPainter
        {
            public List<string> Painted { get; } = new List<string>();

            public string Missing { get; set; }

            /// <summary>The one that it is to be painted into.</summary>
            public List<Cutout> List { get; set; }

            public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
            {
                Assert.That(to, Is.SameAs(List));
                if (name == Missing)
                {
                    return false;
                }

                string sized = size == null ? string.Empty : " stretched";
                Painted.Add($"{name} {from.X},{from.Y}{sized} {(color.Equals(Vector4.One) ? "white" : "coloured")}");
                return true;
            }

            public IFont Font(string name) => throw new NotSupportedException();

            public bool Part(
                List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
                throw new NotSupportedException();

            public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
                throw new NotSupportedException();

            public void GoTo(string name, int frame) => throw new NotSupportedException();

            public void Advance(float seconds) => throw new NotSupportedException();
        }
    }
}

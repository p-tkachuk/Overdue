using NUnit.Framework;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Buttons that keys hold: spec.md, 7.</summary>
    public sealed class ButtonTests
    {
        private const string NOTHING = "", HELD = "held", PRESSED = "held pressed", CLICKED = "pressed released",
            RELEASED = "released";

        private MadeUpProgram program;

        [SetUp]
        public void Begin()
        {
            program = new MadeUpProgram().Begin();
            program.Run("bind w +forward; bind UPARROW +forward; bind mouse1 +lmb; bind SHIFT +fast");
            program.Run("alias +fast \"test_fast 1; +speed\"; alias -fast \"test_fast 0; -speed\"");
        }

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void AButtonIsPressedForOneRunAndHeldUntilTheKeyIsLetGo()
        {
            program.Keys.Press("w");
            Assert.That(See("forward"), Is.EqualTo(NOTHING));
            Assert.That(Next("forward"), Is.EqualTo(PRESSED));
            Assert.That(Next("forward"), Is.EqualTo(HELD));
            program.Keys.Press("w");
            Assert.That(Next("forward"), Is.EqualTo(HELD), "It is down already.");
            Assert.That(See("Forward"), Is.EqualTo(HELD));
            Assert.That(See("back"), Is.EqualTo(NOTHING));

            program.Keys.Release("w");
            Assert.That(Next("forward"), Is.EqualTo(RELEASED));
            Assert.That(Next("forward"), Is.EqualTo(NOTHING));
        }

        [Test]
        public void AClickBetweenTwoRunsIsNotLost()
        {
            program.Keys.Press("MOUSE1");
            program.Keys.Release("MOUSE1");
            Assert.That(Next("lmb"), Is.EqualTo(CLICKED));
            Assert.That(Next("lmb"), Is.EqualTo(NOTHING));
        }

        [Test]
        public void TwoKeysHoldAButtonUntilBothAreUp()
        {
            program.Keys.Press("w");
            Next("forward");
            program.Keys.Press("UPARROW");
            Assert.That(Next("forward"), Is.EqualTo(HELD));
            program.Keys.Release("w");
            Assert.That(Next("forward"), Is.EqualTo(HELD));
            program.Keys.Release("UPARROW");
            Assert.That(Next("forward"), Is.EqualTo(RELEASED));
        }

        [Test]
        public void ALineWithoutAKeyLetsGoOfAButtonThatIsHeld()
        {
            program.Keys.Press("w");
            program.Keys.Press("UPARROW");
            Next("forward");
            program.Run("-forward");
            Assert.That(See("forward"), Is.EqualTo(RELEASED));

            Next("forward");
            program.Keys.Release("w");
            Assert.That(Next("forward"), Is.EqualTo(NOTHING));
            program.Keys.Press("w");
            Assert.That(Next("forward"), Is.EqualTo(PRESSED));
        }

        [Test]
        public void ALineWithoutAKeyHoldsAButton()
        {
            program.Run("+mlook");
            Assert.That(See("mlook"), Is.EqualTo(PRESSED));
            Assert.That(Next("mlook"), Is.EqualTo(HELD));
            program.Run("-mlook");
            Assert.That(See("mlook"), Is.EqualTo(RELEASED));
        }

        [Test]
        public void AnAliasCanHoldAButton()
        {
            program.Keys.Press("SHIFT");
            Assert.That(Next("speed"), Is.EqualTo(PRESSED));
            program.Keys.Release("SHIFT");
            Assert.That(Next("speed"), Is.EqualTo(RELEASED));
            Assert.That(program.Commands.Carried, Is.EqualTo(new[] { "test_fast|1", "test_fast|0" }));
        }

        [Test]
        public void AButtonStaysHeldWhileAnotherSetIsInUse()
        {
            program.Keys.Press("w");
            program.Run("pushbind; unbindall");
            Assert.That(Next("forward"), Is.EqualTo(HELD));
            program.Keys.Release("w");
            Assert.That(Next("forward"), Is.EqualTo(RELEASED));
        }

        [TestCase("forward")]
        [TestCase("back")]
        [TestCase("moveleft")]
        [TestCase("moveright")]
        [TestCase("moveup")]
        [TestCase("movedown")]
        [TestCase("left")]
        [TestCase("right")]
        [TestCase("speed")]
        [TestCase("actiona")]
        [TestCase("mlook")]
        [TestCase("lmb")]
        [TestCase("rmb")]
        [TestCase("cmb")]
        public void TheseAreTheButtons(string name)
        {
            program.Run("bind h +" + name);
            program.Keys.Press("h");
            Assert.That(Next(name), Is.EqualTo(PRESSED));
            Assert.That(program.Commands.Unknown, Is.Empty);
        }

        [Test]
        public void AnotherNameIsNoButton() => Assert.That(See("nothing"), Is.EqualTo(NOTHING));

        private string Next(string name)
        {
            program.Console.Run();
            return See(name);
        }

        private string See(string name)
        {
            ButtonState state = program.Keys.Button(name);
            return ((state.IsHeld ? "held " : "") + (state.WasPressed ? "pressed " : "")
                + (state.WasReleased ? "released" : "")).Trim();
        }
    }
}

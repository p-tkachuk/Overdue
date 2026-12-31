using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mend of the window that starts the ride of a lift, in a file of its name with made-up contents.
    /// </summary>
    public sealed class LiftWindowTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsMissingSounds = true;
        }

        [TestCase(true, "global08", "1:801", "click")]
        [TestCase(false, "global08", "1:801", "")]
        [TestCase(true, "global07", "1:801", "")]
        [TestCase(true, "global08", "1:802", "")]
        public void ItAsksForTheLiftUnderItsName(bool isOn, string file, string entry, string expected)
        {
            stage.Choices.MendsMissingSounds = isOn;
            stage.Level.Switch("1:1", Command.Set("elev_bank", 12), Command.Goto(entry)).Switch(
                entry, Command.If(new Sum(new Sum("x", "==", 0), "&&", new Sum("@elev_bank", ">", 0)),
                    Command.If(new Sum("@last_button", "!=", 1), Command.Line("click"))));
            stage.Enter(file).Do("1:1");

            Assert.That(string.Join(" ", stage.Taken()), Is.EqualTo(expected));
        }

        [Test]
        public void WithoutALiftItIsSilent()
        {
            stage.Level.Switch("1:801", Command.If(new Sum("@elev_bank", ">", 0), Command.Line("click")));
            stage.Enter("global08").Do("1:801");

            Assert.That(stage.Taken(), Is.Empty);
        }
    }
}

using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mend that calls a lift down for a party that comes in below, in a file with the name and the numbers for
    /// which it is and with made-up contents.
    /// </summary>
    public sealed class LiftPlaceTests
    {
        private const string FILE = "bricksc2", ENTERED = "8:0001", CALL = "8:2402", RIDES = "bricksc2_playelevscript";

        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsBlockedWays = true;
        }

        [TestCase(true, "BricksC2", "wave pathtarget low target lift greet")]
        [TestCase(false, "BricksC2", "wave greet")]
        [TestCase(true, "bricksc", "wave greet")]
        public void ItComesDownForWhoComesInBelow(bool isOn, string file, string expected)
        {
            stage.Choices.MendsBlockedWays = isOn;
            AddEntered();
            AddCall();

            Assert.That(ToldIn(file), Is.EqualTo(expected));
        }

        // The ride brings it down with the party on it. It must not leave before.
        [Test]
        public void ItWaitsForWhoRidesDownAndIsCalledTheNextTime()
        {
            AddEntered();
            AddCall();
            stage.Level.Switch("1:1", Command.Set(RIDES, 1), Command.Goto(ENTERED));

            Assert.That(ToldIn(FILE, "1:1"), Is.EqualTo("wave playscene ride greet"));
            stage.Do(ENTERED);
            Assert.That(string.Join(" ", stage.Taken()), Is.EqualTo("wave pathtarget low target lift greet"));
        }

        [Test]
        public void WithoutTheEntryThatCallsItNothingChanges()
        {
            AddEntered();

            Assert.That(ToldIn(FILE), Is.EqualTo("wave greet"));
        }

        private void AddEntered() => stage.Level.Switch(
            ENTERED, Command.Line("wave"),
            Command.If(new Sum(RIDES, "==", 1), Command.Scene("ride"), Command.Set(RIDES, 0)), Command.Line("greet"));

        private void AddCall() => stage.Level.Switch(CALL, Command.PathTarget("low"), Command.Target("lift"));

        private string ToldIn(string file, string entry = ENTERED)
        {
            stage.Enter(file).Do(entry);
            return string.Join(" ", stage.Taken());
        }
    }
}

using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mend of the place where somebody comes and goes without her sounds, in a file of its name with made-up
    /// contents.
    /// </summary>
    public sealed class ArrivalSoundTests
    {
        private const string COMES = "AI_SpawnEntity @fatima_handle holo";
        private const string GOES = "AI_DestroyEntity @fatima_handle";
        private const string SOUND = "playsound cine/fatima/Fatima_amb_end_a.wav";
        private const string HUM = "battle/character_boots_com/boots_fat_screen_loop.wav";

        private DialogStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new DialogStage();
            stage.Choices.MendsMissingSounds = true;
        }

        [Test]
        public void SheComesWithHerSoundAndAHum()
        {
            stage.Level.Switch("1:1", Command.Line("turn"), Command.Line(COMES), Command.Line("wave"));
            stage.Enter("slounge").Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "turn", COMES, SOUND, "loopsound " + HUM, "wave" }));
        }

        [Test]
        public void SheGoesWithHerSoundAndTheHumEnds()
        {
            stage.Level.Switch("1:2", Command.Line("turn"), Command.Line(GOES), Command.Line("wave"));
            stage.Enter("slounge").Do("1:2");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "turn", SOUND, "stopsound " + HUM, GOES, "wave" }));
        }

        [Test]
        public void WhatShowsHerBetweenTheTwoStaysAsItIs()
        {
            stage.Level.Switch("1:1", Command.Line("ANIM_PlayAnim @fatima_handle talk"));
            stage.Enter("slounge").Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "ANIM_PlayAnim @fatima_handle talk" }));
        }

        [Test]
        public void AnEntryThatHasASoundOfHersStaysAsItIs()
        {
            stage.Level.Switch("1:1", Command.Line(COMES), Command.Line("loopsound " + HUM));
            stage.Enter("slounge").Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { COMES, "loopsound " + HUM }));
        }

        [TestCase("slounge", false)]
        [TestCase("market", true)]
        public void ItIsForThatPlaceAndForThePlayerWhoWantsIt(string file, bool isOn)
        {
            stage.Choices.MendsMissingSounds = isOn;
            stage.Level.Switch("1:1", Command.Line(COMES));
            stage.Enter(file).Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { COMES }));
        }
    }
}

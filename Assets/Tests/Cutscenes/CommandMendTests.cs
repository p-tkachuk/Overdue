using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Cutscenes;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>
    /// Our mend of commands that the game's scripts write wrongly, which is off until it is turned on.
    /// </summary>
    public sealed class CommandMendTests
    {
        private readonly Choices choices = new Choices();
        private ICutscenes cutscenes;

        [SetUp]
        public void SetUp() => cutscenes = CutscenesUnderTest.Create(choices);

        [TestCase("soondpitch=1,.5,.7,200", "soundpitch 1 .5 .7 200")]
        [TestCase("loopanim=2,a,1", "animloop 2 a 1")]
        [TestCase("animlopo=3,b,0", "animloop 3 b 0")]
        [TestCase("linkent_PlayerChar1,0", "linkent PlayerChar1 0")]
        [TestCase("colorlerp=0,0,0,1,1,1", "colorlerp 0 0 0 1 1 1 0.6")]
        [TestCase("morphmodex=12,2,", "morphmodex 12 2 0 1")]
        [TestCase("floor=1; MorphModeX=12,2 ;hidden=0", "floor 1; morphmodex 12 2 0 1; hidden 0")]
        public void ACommandThatIsWrittenWronglyIsReadAsItIsMeant(string text, string expected)
        {
            choices.MendsSceneCommands = true;
            Assert.That(Read(text), Is.EqualTo(expected));
        }

        [TestCase("soondpitch=1,.5,.7,200")]
        [TestCase("loopanim=2,a,1")]
        [TestCase("linkent_PlayerChar1,0")]
        [TestCase("colorlerp=0,0,0,1,1,1")]
        [TestCase("morphmodex=12,2,")]
        public void WithoutTheChoiceItIsLeftOut(string text)
        {
            choices.MendsSceneCommands = false;
            var warnings = new List<string>();
            Assert.That(cutscenes.Split(0, text, warnings), Is.Empty);
            Assert.That(warnings.Count, Is.EqualTo(1));
        }

        [TestCase("colorlerp=0,0,0,1,1,1,.7", "colorlerp 0 0 0 1 1 1 .7")]
        [TestCase("colorlerp=0,0,0,1,1", "")]
        [TestCase("morphmodex=12,2,1,.5", "morphmodex 12 2 1 .5")]
        [TestCase("morphmodex=12,2,1", "")]
        [TestCase("#soondpitch=1,.5,.7,200", "")]
        [TestCase("linkent=PlayerChar1,0", "linkent PlayerChar1 0")]
        [TestCase("soundpitch=1,.5,.7,200", "soundpitch 1 .5 .7 200")]
        public void OthersStay(string text, string expected)
        {
            choices.MendsSceneCommands = true;
            Assert.That(Read(text), Is.EqualTo(expected));
        }

        [Test]
        public void AScriptThatPlaysHasThemToo()
        {
            choices.MendsSceneCommands = true;
            IPlayback playback = cutscenes.Read(new ScriptText().Orders(0, (0f, "loopanim=2,a,1")).ToBytes()).Play();
            playback.StartBesideTheGame();
            Assert.That(playback.TakeCommands(null).Single().Name, Is.EqualTo("animloop"));
        }

        private string Read(string text) => string.Join(
            "; ", cutscenes.Split(0, text, null).Select(one => string.Join(" ", one.Arguments.Prepend(one.Name))));
    }
}

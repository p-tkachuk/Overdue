using System.Globalization;
using NUnit.Framework;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Variables: spec.md, 1.</summary>
    public sealed class VariableTests
    {
        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram().Begin();

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void ALineMakesAVariableAndABareNameChangesIt()
        {
            program.Run("set lamp \"a b\"");
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("a b"));

            program.Run("lamp 3");
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("3"));
        }

        [Test]
        public void ABareNameAloneTellsTheText()
        {
            program.Run("set lamp bright\nlamp");
            Assert.That(program.Log, Has.Count.EqualTo(1));
            Assert.That(program.Log[0], Does.Contain("bright"));
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("bright"));
        }

        [Test]
        public void ABareNameMakesNoVariableButChangesOneThatAPartHasAdded()
        {
            program.Run("lamp 3");
            Assert.That(program.Settings.Text("lamp"), Is.Empty);
            Assert.That(program.Commands.Unknown, Is.EqualTo(new[] { "lamp" }));

            program.Settings.Add("lamp", "1");
            program.Run("lamp 4");
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("4"));
            Assert.That(program.Commands.Unknown, Has.Count.EqualTo(1));
        }

        [Test]
        public void AVariableThatIsThereKeepsItsValueWhenAPartAddsIt()
        {
            program.Run("set lamp 7");
            program.Settings.Add("Lamp", "1");
            program.Settings.Add("other", "1");
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo("7"));
            Assert.That(program.Settings.Text("other"), Is.EqualTo("1"));
        }

        [Test]
        public void NamesCountWithoutCase()
        {
            program.Run("SET Lamp 1; lAMP 2");
            Assert.That(program.Settings.Text("LAMP"), Is.EqualTo("2"));
        }

        [TestCase("8", 8f)]
        [TestCase("-0.11", -0.11f)]
        [TestCase(".5", 0.5f)]
        [TestCase("1.400000", 1.4f)]
        [TestCase("word", 0f)]
        [TestCase("", 0f)]
        public void ATextIsReadAsANumber(string text, float number)
        {
            program.Settings.Set("lamp", text);
            Assert.That(program.Settings.Number("lamp"), Is.EqualTo(number));
        }

        [Test]
        public void ANameThatIsNotThereIsEmpty()
        {
            Assert.That(program.Settings.Text("nothing"), Is.Empty);
            Assert.That(program.Settings.Number("nothing"), Is.Zero);
        }

        [TestCase(5f, "5")]
        [TestCase(-1f, "-1")]
        [TestCase(0f, "0")]
        [TestCase(0.3f, "0.300000")]
        [TestCase(-0.05f, "-0.050000")]
        [TestCase(1.4f, "1.400000")]
        public void ANumberIsWrittenAsTheGameDoes(float number, string text)
        {
            program.Settings.Set("lamp", number);
            Assert.That(program.Settings.Text("lamp"), Is.EqualTo(text));
        }

        [Test]
        public void TheComputersLanguageDoesNotMatter()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                program.Settings.Set("lamp", 1.5f);
                Assert.That(program.Settings.Text("lamp"), Is.EqualTo("1.500000"));
                Assert.That(program.Settings.Number("lamp"), Is.EqualTo(1.5f));
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void EveryChangeIsCounted()
        {
            int before = program.Settings.Changes;
            program.Settings.Set("lamp", "1");
            int after = program.Settings.Changes;
            Assert.That(after, Is.GreaterThan(before));
            Assert.That(program.Settings.Changes, Is.EqualTo(after));

            program.Run("lamp 2");
            Assert.That(program.Settings.Changes, Is.GreaterThan(after));
        }

        [Test]
        public void EveryWayOfChangingIsCounted()
        {
            program.Files.Write("save/Ann/settings.cfg", "set u_subtitles 2");
            program.Files.Write("save/Bob/settings.cfg", "set u_subtitles 3");
            program.Settings.Load("Ann");
            Assert.That(ChangesBy(() => program.Settings.Load("Bob")), Is.Positive);
            Assert.That(ChangesBy(() => program.Settings.Set("u_e_m_yaw", 0.25f)), Is.Positive);
            Assert.That(ChangesBy(() => program.Settings.Apply(SettingsFor.Walking)), Is.Positive);
            Assert.That(ChangesBy(() => program.Run("set lamp 2")), Is.Positive);
            Assert.That(ChangesBy(() => program.Settings.Add("other", "1")), Is.Positive);
        }

        private int ChangesBy(System.Action act)
        {
            int before = program.Settings.Changes;
            act();
            return program.Settings.Changes - before;
        }
    }
}

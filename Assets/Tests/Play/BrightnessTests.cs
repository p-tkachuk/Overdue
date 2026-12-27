using System;
using NUnit.Framework;
using Overdue.Play;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How bright the picture is, by the player's setting and by the two lines that change it.</summary>
    public sealed class BrightnessTests
    {
        private const string SETTING = "u_gl_gamma";
        private const string MORE = "add_gamma_ten_percent";
        private const string LESS = "reduce_gamma_ten_percent";
        private const float LOWEST = 0.5f;
        private const float HIGHEST = 3f;
        private const float START = 1.25f;

        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            byte[] numbers = MadeUpProgram.Numbers();
            var ofBrightness = new[] { LOWEST, HIGHEST, START };
            Buffer.BlockCopy(
                ofBrightness, 0, numbers, Array.IndexOf(SettingNames.ALL, SETTING) * numbers.Length
                    / SettingNames.ALL.Length, ofBrightness.Length * sizeof(float));
            var tables = new MadeUpTables();
            tables.All["SettingNumbers"] = numbers;
            parts = MadeUpParts.Of(new MadeUpFiles(), _ => { }, tables);
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ThePictureIsAsBrightAsThePlayerHasSetIt()
        {
            Assert.That(Seen(), Is.EqualTo(START), "The one it has at first.");
            Assert.That(Chosen(2f), Is.EqualTo(2f));
            Assert.That(Chosen(0f), Is.EqualTo(START), "The slider does not go there.");
            Assert.That(Chosen(9f), Is.EqualTo(START), "Nor there.");
        }

        [Test]
        public void TwoLinesChangeItUntilTheSettingsArePutToUse()
        {
            Chosen(2f);

            Assert.That(After(MORE), Is.EqualTo(2.1f).Within(0.001f));
            Assert.That(After(LESS), Is.EqualTo(2f).Within(0.001f));
            Assert.That(After(LESS), Is.EqualTo(1.9f).Within(0.001f));
            Assert.That(parts.Settings.Number(SETTING), Is.EqualTo(2f), "What he has chosen stays.");
            parts.Settings.Apply(SettingsFor.Program);
            Assert.That(Seen(), Is.EqualTo(2f));
        }

        [TestCase(MORE, HIGHEST)]
        [TestCase(LESS, LOWEST)]
        public void TheyGoNoFurtherThanTheSlider(string line, float end)
        {
            Chosen(end);

            Assert.That(After(line), Is.EqualTo(end));
        }

        private float Chosen(float value)
        {
            parts.Settings.Set(SETTING, value);
            parts.Settings.Apply(SettingsFor.Program);
            return Seen();
        }

        private float After(string line)
        {
            parts.Console.Add(line);
            return Seen();
        }

        private float Seen()
        {
            game.Frame(new FrameInput(0.05f));
            return game.Shown.Gamma;
        }
    }
}

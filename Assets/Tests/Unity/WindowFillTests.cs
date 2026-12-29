using System.Collections.Generic;
using NUnit.Framework;
using Overdue.App;
using Overdue.Play;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Whether the window fills the screen as the player's settings say.</summary>
    public sealed class WindowFillTests
    {
        private const string WANTED = "u_" + WindowFill.SETTING;

        private readonly List<bool> filled = new List<bool>();

        private Parts parts;
        private WindowFill fill;

        [SetUp]
        public void Begin()
        {
            parts = MadeUpParts.Of(new MadeUpFiles(), _ => { });
            filled.Clear();
            fill = new WindowFill(parts.Settings, filled.Add);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItStaysAsItIsUntilThePlayerChooses()
        {
            fill.Follow();
            parts.Settings.Set(WindowFill.SETTING, -1f);
            fill.Follow();

            Assert.That(filled, Is.Empty);
        }

        [Test]
        public void ItChangesOnceTheChoiceIsPutToUse()
        {
            parts.Settings.Set(WANTED, 1f);
            fill.Follow();
            Assert.That(filled, Is.Empty);

            parts.Settings.Apply(SettingsFor.Program);
            fill.Follow();
            fill.Follow();
            Assert.That(filled, Is.EqualTo(new[] { true }));

            parts.Settings.Set(WANTED, 0f);
            parts.Settings.Apply(SettingsFor.Program);
            fill.Follow();
            Assert.That(filled, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void AnotherSettingLeavesItAlone()
        {
            parts.Settings.Set(WindowFill.SETTING, 1f);
            fill.Follow();
            parts.Settings.Set("gl_gamma", 2f);
            fill.Follow();

            Assert.That(filled, Has.Count.EqualTo(1));
        }
    }
}

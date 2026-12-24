using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The 38 settings, their numbers and what they are for: spec.md, 3.</summary>
    public sealed class SettingTests
    {
        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram().Begin();

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void EverySettingHasItsNumbersFromTheTable()
        {
            for (int row = 0; row < SettingNames.ALL.Length; row++)
            {
                string name = SettingNames.ALL[row];
                (float lowest, float highest, float start) = SettingNames.Numbers(row);
                Assert.That(program.Settings.Start(name), Is.EqualTo(start), name);
                Assert.That(program.Settings.Text(name), Is.EqualTo(SettingNames.Start(name)), name);
                bool hasRange = program.Settings.TryRange(name, out float low, out float high);
                Assert.That(hasRange, Is.EqualTo(row % 5 != 4), name);
                if (row % 5 != 4)
                {
                    Assert.That((low, high), Is.EqualTo((lowest, highest)), name);
                }
            }
        }

        [Test]
        public void ANameThatIsNoSettingHasNoNumbers()
        {
            program.Settings.Set("lamp", "5");
            Assert.That(program.Settings.Start("lamp"), Is.Zero);
            Assert.That(program.Settings.TryRange("lamp", out _, out _), Is.False);
        }

        [Test]
        public void TheNumbersStayWhenASettingChanges()
        {
            program.Settings.Set("u_e_sensitivity", 7.5f);
            Assert.That(program.Settings.Start("U_E_Sensitivity"), Is.Zero);
            Assert.That(program.Settings.TryRange("U_E_Sensitivity", out float lowest, out float highest));
            Assert.That((lowest, highest), Is.EqualTo((0f, 10f)));
        }

        [TestCase(0)]
        [TestCase(1367)]
        public void WithoutTheTableEverySettingIsOne(int length)
        {
            program.Texts.All["SettingNumbers"] = MadeUpProgram.Numbers().Take(length).ToArray();
            program.Begin();
            foreach (string name in SettingNames.ALL)
            {
                Assert.That(program.Settings.Text(name), Is.EqualTo("1"), name);
                Assert.That(program.Settings.Start(name), Is.EqualTo(1f), name);
                Assert.That(program.Settings.TryRange(name, out _, out _), Is.False, name);
            }
        }

        [Test]
        public void EachUseHasItsSettings()
        {
            foreach (string name in SettingNames.ALL)
            {
                program.Settings.Set(name, "11");
            }

            foreach ((SettingsFor use, string beginning) in new[]
            {
                (SettingsFor.Walking, "u_e_"), (SettingsFor.Standing, "u_i_"), (SettingsFor.Program, "u_"),
            })
            {
                string[] variables = SettingNames.ALL.Select(Variable).Distinct().ToArray();
                foreach (string variable in variables)
                {
                    program.Settings.Set(variable, "before");
                }

                program.Settings.Apply(use);
                foreach (string variable in variables)
                {
                    bool isUsed = SettingNames.ALL.Contains(beginning + variable);
                    Assert.That(program.Settings.Text(variable), Is.EqualTo(isUsed ? "11" : "before"),
                        $"{use} {variable}");
                }
            }
        }

        [Test]
        public void AVariableInUseIsWrittenAsTheGameWritesNumbers()
        {
            program.Settings.Set("u_e_sensitivity", "0.5");
            program.Settings.Set("u_e_m_yaw", "3.000");
            program.Settings.Apply(SettingsFor.Walking);
            Assert.That(program.Settings.Text("sensitivity"), Is.EqualTo("0.500000"));
            Assert.That(program.Settings.Text("m_yaw"), Is.EqualTo("3"));
            Assert.That(program.Settings.Text("u_e_sensitivity"), Is.EqualTo("0.5"));
        }

        [Test]
        public void ALineCanChangeWhatIsInUseUntilTheNextTime()
        {
            program.Settings.Set("u_i_m_pitch", 0.5f);
            program.Settings.Apply(SettingsFor.Standing);
            program.Run("m_pitch -0.022");
            Assert.That(program.Settings.Number("m_pitch"), Is.EqualTo(-0.022f));
            Assert.That(program.Settings.Number("u_i_m_pitch"), Is.EqualTo(0.5f));

            program.Settings.Apply(SettingsFor.Standing);
            Assert.That(program.Settings.Number("m_pitch"), Is.EqualTo(0.5f));
        }

        private static string Variable(string name) => name.Substring(name[3] == '_' ? 4 : 2);
    }
}

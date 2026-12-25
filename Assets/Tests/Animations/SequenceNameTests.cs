using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Which sequence of a model a name means, and the numbers that files have instead of names.</summary>
    public sealed class SequenceNameTests
    {
        private MadeUpStage stage;

        [SetUp]
        public void SetUp() => stage = new MadeUpStage();

        [TestCase("talk_b", "talk_b")]
        [TestCase("Talk_b", "talk_b")]
        [TestCase("TALK_a", "talk_a")]
        [TestCase("talk_B", "talk_a", Description = "No model has a capital letter")]
        [TestCase("talk_x", "talk_a", Description = "The first of them where the letter is missing")]
        [TestCase("sleep_c", "sleep_a")]
        [TestCase("turn_r", "turn_r")]
        public void TheLetterChoosesElseItIsTheFirst(string asked, string shown)
        {
            Entity clerk = stage.Clerk();
            clerk.Animation.Ask(new Act(asked, ActKind.Loop));
            stage.Pass(0.2f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo(shown)));
        }

        [Test]
        public void WhatIsDoneIsTheNameUpToTheFirstLine()
        {
            (Entity dancer, _) = stage.With(
                MadeUpStage.Kind(Nature.Character), ("amb_a", 3), ("dance2_a", 4), ("danced_a", 4), ("dance_c", 5));
            dancer.Animation.Ask(new Act("dance_a", ActKind.Loop));
            stage.Pass(0.2f);
            Assert.That(stage.NameOf(dancer), Is.EqualTo("dance_c"));
        }

        [Test]
        public void ANameWithoutALetterIsWhatIsDone()
        {
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("walk_a", 3), ("amb", 4));
            stage.Pass(0.3f);
            Assert.That(stage.NameOf(one), Is.EqualTo("amb"));
            Assert.That(stage.PlaceIn(one), Is.EqualTo(3f).Within(0.5f));
        }

        [TestCase("talk_a", 0.7f)]
        [TestCase("talk_z", 0.7f)]
        [TestCase("WAVE_a", 0.1f)]
        [TestCase("fly_a", 0f)]
        public void ItIsKnownHowLongASequenceTakes(string name, float seconds)
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.1f);
            Assert.That(stage.Run.SecondsOf(clerk, name), Is.EqualTo(seconds).Within(0.001f));
        }

        [Test]
        public void OneWithoutAModelTakesNoTime()
        {
            Entity bare = stage.Clerk();
            bare.Look.Model = null;
            stage.Pass(0.1f);
            Assert.That(stage.Run.SecondsOf(bare, "talk_a"), Is.Zero);
        }

        [TestCase(1, 'c', "amb_c")]
        [TestCase(3, 'a', "dance_a")]
        [TestCase(4, 'b', "dance2_b")]
        [TestCase(0, 'a', null)]
        [TestCase(5, 'a', null)]
        [TestCase(255, 'a', null)]
        public void ANumberStandsForWhatIsDone(int number, char letter, string name) =>
            Assert.That(stage.Part.NameOf(number, letter), Is.EqualTo(name));

        [TestCase("amb_c", 1)]
        [TestCase("Walk_a", 2)]
        [TestCase("dance_a", 3)]
        [TestCase("dance2_a", 4)]
        [TestCase("sing_a", 0)]
        [TestCase("dance", 0)]
        public void ANameHasANumber(string name, int number) =>
            Assert.That(stage.Part.NumberOf(name), Is.EqualTo(number));
    }
}

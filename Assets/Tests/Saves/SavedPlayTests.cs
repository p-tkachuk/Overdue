using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody plays.</summary>
    internal sealed class SavedPlayTests : SaveTestBase
    {
        [Test]
        public void SomebodyDoesByHimselfWhatHeDid()
        {
            Assert.That(OnlyMade(Own(4, 'c')).Animation.Own, Is.EqualTo("talk_c"));
            Assert.That(OnlyMade(Own(0, 'c')).Animation.Own, Is.EqualTo("amb_a"));
            Assert.That(OnlyMade(Own(200, 'c')).Animation.Own, Is.EqualTo("amb_a"));
        }

        [TestCase(4, ActKind.Once, 0)]
        [TestCase(5, ActKind.Loop, 0)]
        [TestCase(1, ActKind.Loop, 0)]
        [TestCase(0x84, ActKind.Hold, 0)]
        [TestCase(0x80, ActKind.Hold, 0)]
        [TestCase(0x104, ActKind.Frame, 64123)]
        public void SomebodyPlaysWhatHeWasAskedFor(int bits, ActKind kind, int frame)
        {
            Animation animation = OnlyMade(
                new WrittenEntity(2, "character").Plays(2, 'b', bits, 64123)).Animation;

            Assert.That(animation.IsAsked, Is.True);
            Act act = animation.Asked.Single();
            Assert.That(act.Sequence, Is.EqualTo("walk_b"));
            Assert.That(act.Kind, Is.EqualTo(kind));
            Assert.That(act.Frame, Is.EqualTo(frame));
        }

        [Test]
        public void AFrameOfTheWholeModelNeedsNoSequence()
        {
            Animation animation = OnlyMade(new WrittenEntity(2, "character").Plays(0, '\0', 0x204, 17)).Animation;

            Act act = animation.Asked.Single();
            Assert.That(act.Sequence, Is.Null);
            Assert.That(act.Kind, Is.EqualTo(ActKind.Frame));
            Assert.That(act.Frame, Is.EqualTo(17));
        }

        [Test]
        public void ASequenceThatThereIsNotIsNotAskedFor()
        {
            Assert.That(OnlyMade(new WrittenEntity(2, "character").Plays(255, '\0', 0x44)).Animation.IsAsked, Is.False);
            Assert.That(OnlyMade(new WrittenEntity(2, "character").Plays(2, '\0', 5)).Animation.IsAsked, Is.False);
        }

        [Test]
        public void NothingIsAskedForWithoutTheBitThatSaysSo()
        {
            WrittenEntity stands = new WrittenEntity(2, "character").Plays(2, 'b', 5);
            stands.Bytes[2124] = 2;

            Assert.That(OnlyMade(stands).Animation.IsAsked, Is.False);
        }

        [Test]
        public void TheSaveCountsMoreThanTheWordOfTheMap()
        {
            Animation animation = Only(
                Own(1, 'c').Plays(2, 'a', 4), "classname", "character", "default_anim", "talk_b").Animation;

            Assert.That(animation.Own, Is.EqualTo("amb_c"));
            Assert.That(animation.Asked.Single().Sequence, Is.EqualTo("walk_a"));
        }

        private static WrittenEntity Own(int number, char letter)
        {
            var somebody = new WrittenEntity(2, "character");
            somebody.Bytes[437] = (byte)number;
            somebody.Bytes[436] = (byte)letter;
            return somebody;
        }
    }
}

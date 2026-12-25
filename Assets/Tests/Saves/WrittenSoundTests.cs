using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The lasting sound of an entity, which a save has as the number of a name.</summary>
    internal sealed class WrittenSoundTests : WriteTestBase
    {
        private const int NAMES = 519, HEARD = 0x4000, USUAL_LOUDNESS = 127 << 16;

        [Test]
        public void ASoundThatTheLevelKnowsIsFoundByItsName()
        {
            UnpackedSave written = Hums(new WrittenEntity(2, "crate"), "Wind\\LOW.wav", (3, "rain.wav"), (7, "wind/low.wav"),
                (9, "wind/low.wav"));

            Assert.That((written.Entity(2).Whole(72), written.Entity(2).Whole(76)), Is.EqualTo((7 + HEARD + USUAL_LOUDNESS, 0)));
            Assert.That(written.Field(NAMES + 1), Is.Empty);
        }

        [Test]
        public void ANewSoundGetsTheFirstNumberThatIsFree()
        {
            UnpackedSave written = Hums(new WrittenEntity(2, "crate"), "sea\\High.wav", (1, "a.wav"), (2, "b.wav"), (4, "c.wav"));

            Assert.That((written.Field(NAMES + 3), written.Entity(2).Whole(72) & 255), Is.EqualTo(("sea/High.wav", 3)));
        }

        [Test]
        public void TwoNewSoundsGetTwoNumbersAndOneThatIsTheSameNone()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(2, "crate"), new WrittenEntity(3, "crate"),
                new WrittenEntity(4, "crate"));

            UnpackedSave written = Written(map, save, level =>
            {
                level.Find(2).Hum = "a.wav";
                level.Find(3).Hum = "b.wav";
                level.Find(4).Hum = "A.wav";
            });

            Assert.That(new[] { 2, 3, 4 }.Select(number => written.Entity(number).Whole(72) & 255), Is.EqualTo(new[] { 1, 2, 1 }));
            Assert.That((written.Field(NAMES + 1), written.Field(NAMES + 2), written.Field(NAMES + 3)), Is.EqualTo(("a.wav", "b.wav", "")));
        }

        [Test]
        public void WhenNoNumberIsFreeNothingIsWritten()
        {
            UnpackedSave written = Hums(new WrittenEntity(2, "crate"), "new.wav",
                Enumerable.Range(1, 255).Select(number => (number, $"{number}.wav")).ToArray());

            Assert.That(written.Entity(2).Bytes, Is.EqualTo(Old));
        }

        [TestCase(0f, 0f, 127, 0, 0f)]
        [TestCase(1f, 1f, 255, 63, 0f)]
        [TestCase(0.3f, 3.99f, 76, 251, 0f)]
        [TestCase(1f, 4f, 255, 252, 0f)]
        [TestCase(1f, 5f, 255, 0, 5f)]
        [TestCase(1f, -1f, 255, 0, -1f)]
        public void HowLoudItIsAndHowItGetsLostGoWithIt(float loudness, float lost, int loud, int near, float far)
        {
            UnpackedSave.SavedNumbers crate = Hums(new WrittenEntity(2, "crate").Float(1740, loudness).Float(1744, lost),
                "a.wav").Entity(2);

            Assert.That((crate.Byte(72), crate.Byte(73), crate.Byte(74), crate.Byte(75), crate.Float(76)),
                Is.EqualTo((1, 0x40, loud, near, far)));
        }

        [Test]
        public void ATurningBodyHasAnotherBit() => Assert.That(Changed(new WrittenEntity(2, "func_rotating"), one => one.Hum = "a.wav",
            "classname", "func_rotating").Whole(72), Is.EqualTo(1 + 0x4400 + USUAL_LOUDNESS));

        [Test]
        public void SilenceIsNothing()
        {
            UnpackedSave.SavedNumbers speaker = Changed(new WrittenEntity(2, "target_speaker").Whole(200, 1).Whole(72, 0x7F4005).Float(76,
                7f),
                one => one.Hum = null, "classname", "target_speaker", "noise", "a.wav");

            Assert.That((speaker.Whole(72), speaker.Whole(76)), Is.EqualTo((0, 0)));
        }

        [Test]
        public void ADoorThatStandsDoesNotGetItsHumWritten() =>
            Assert.That(Changed(new WrittenEntity(2, "func_door").Whole(1988, 1), one => one.Hum = "a.wav", "classname", "func_door").Bytes,
                Is.EqualTo(Old));

        private UnpackedSave Hums(WrittenEntity entity, string name, params (int Number, string Name)[] known)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(entity);
            foreach ((int number, string sound) in known)
            {
                save.WithSound(number, sound);
            }

            return Written(map, save, level => level.Find(2).Hum = name);
        }
    }
}

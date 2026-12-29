using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>The numbers of the sounds in a level that comes from no save.</summary>
    internal sealed class EnteredSoundTests : EnteredTestBase
    {
        private const int FIRST = 520;

        [Test]
        public void SoundsHaveTheOrderInWhichTheMapWritesThem()
        {
            SavedMap map = new SavedMap().With("classname", "target_speaker", "noise", "sea.wav")
                .With("classname", "func_door", "noise", "open.wav;move.wav;shut.wav", "noise2", "lock.wav;sea.wav;click.wav")
                .With("classname", "func_door_rotating", "noise", "creak.wav").With("classname", "func_plat", "noise", "lift.wav;hum.wav")
                .With("classname", "func_train", "noise", "rails.wav").With("classname", "target_speaker", "noise", "gull.mp3");

            Assert.That(SoundsOf(map), Is.EqualTo(new[]
            {
                "sea.wav", "open.wav", "move.wav", "shut.wav", "lock.wav", "click.wav", "creak.wav", "lift.wav", "hum.wav", "rails.wav",
                "gull.mp3",
            }));
        }

        [Test]
        public void OnlyADoorHasSecondSoundsAndAButtonHasNone() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "func_button", "noise", "click.wav")
                .With("classname", "func_plat", "noise", "lift.wav", "noise2", "other.wav")
                .With("classname", "func_train", "noise2", "rails.wav")), Is.EqualTo(new[] { "lift.wav" }));

        [Test]
        public void ADoorOrATrainThatIsToldSoHasNoSoundsOfItsWay() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "func_door", "noise", "open.wav", "noise2", "lock.wav", "sounds", "1")
                .With("classname", "func_door_rotating", "noise", "creak.wav", "sounds", "1")
                .With("classname", "func_train", "noise", "rails.wav", "sounds", "1")
                .With("classname", "func_plat", "noise", "lift.wav", "sounds", "1")
                .With("classname", "func_door", "noise", "gate.wav", "sounds", "2")), Is.EqualTo(new[] { "lift.wav", "gate.wav" }));

        [Test]
        public void AnybodyWithTheBitOneIsHeardFromTheBeginning() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "crate", "noise", "buzz.wav", "spawnflags", "3")
                .With("classname", "crate", "noise", "silent.wav", "spawnflags", "2")
                .With("classname", "character", "noise", "snore.wav", "spawnflags", "1")), Is.EqualTo(new[] { "buzz.wav", "snore.wav" }));

        [Test]
        public void ADoorWithTheBitOneHasAllOfItsNamesAsOneMore() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "func_door", "noise", "a.wav;b.wav", "spawnflags", "1")),
                Is.EqualTo(new[] { "a.wav", "b.wav", "a.wav;b.wav" }));

        [Test]
        public void ASpeakerHasOneNameWhateverIsInIt() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "target_speaker", "noise", "a;b.wav")), Is.EqualTo(new[] { "a;b.wav" }));

        [Test]
        public void EmptyNamesHaveNoNumber() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "func_door", "noise", "a.wav;;c.wav")
                .With("classname", "crate", "noise", "", "spawnflags", "1")), Is.EqualTo(new[] { "a.wav", "c.wav" }));

        [Test]
        public void NamesAreTheSameOnlyLetterByLetter() =>
            Assert.That(SoundsOf(new SavedMap().With("classname", "target_speaker", "noise", "sea\\Gull.wav")
                .With("classname", "target_speaker", "noise", "sea/Gull.wav").With("classname", "target_speaker", "noise", "sea/gull.wav")
                .With("classname", "target_speaker", "noise", "\\sea\\Gull.wav")),
                Is.EqualTo(new[] { "sea/Gull.wav", "sea/gull.wav", "/sea/Gull.wav" }));

        [Test]
        public void WhoHasGoneSinceHasStillANumber()
        {
            SavedMap map = new SavedMap().With("classname", "target_speaker", "noise", "sea.wav")
                .With("classname", "target_speaker", "noise", "gull.wav");

            UnpackedSave written = Written(map, level => level.Remove(level.Find(2)));

            Assert.That((written.Field(FIRST), written.Field(FIRST + 1), written.Entity(3).Whole(256)),
                Is.EqualTo(("sea.wav", "gull.wav", 2)));
        }

        [TestCase("sea/gull.wav", 2)]
        [TestCase("sea/Gull.wav", 1)]
        [TestCase("SEA/gull.wav", 1)]
        public void ANameThatIsTheSameLetterByLetterComesFirst(string name, int expected)
        {
            UnpackedSave written = Written(
                new SavedMap().With("classname", "target_speaker", "noise", "sea/Gull.wav")
                    .With("classname", "target_speaker", "noise", "sea/gull.wav").With("classname", "crate"),
                level => level.Find(4).Hum = name);

            Assert.That(written.Entity(4).Whole(72) & 0xFF, Is.EqualTo(expected));
        }

        [Test]
        public void ASoundThatTheMapDoesNotHaveComesBehind()
        {
            UnpackedSave written = Written(
                new SavedMap().With("classname", "target_speaker", "noise", "sea.wav").With("classname", "crate"),
                level => level.Find(3).Hum = "bees.wav");

            Assert.That((written.Field(FIRST), written.Field(FIRST + 1), written.Entity(3).Whole(72) & 0xFF),
                Is.EqualTo(("sea.wav", "bees.wav", 2)));
        }

        private string[] SoundsOf(SavedMap map)
        {
            UnpackedSave written = Written(map);
            return Enumerable.Range(FIRST, 255).Select(written.Field).TakeWhile(name => name.Length > 0).ToArray();
        }
    }
}

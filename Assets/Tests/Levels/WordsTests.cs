using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class WordsTests
    {
        [Test]
        public void AThingHasTheWordsOfTheMapInAnyCase()
        {
            Entity entity = Enter("classname", "crate", "Message", "Fragile", "wieght", "40");

            Assert.That(entity.Words["message"], Is.EqualTo("Fragile"));
            Assert.That(entity.Words["wieght"], Is.EqualTo("40"));
        }

        [Test]
        public void AKeyWithNothingBehindItStays() =>
            Assert.That(Enter("classname", "crate", "message", "").Words["message"], Is.Empty);

        [Test]
        public void TheMapKeepsItsWords()
        {
            WrittenMap map = new WrittenMap().With("classname", "hero", "targetname", "carl")
                .With("classname", "func_door", "model", "*1");
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival());

            Assert.That(map.Things[1]["targetname"], Is.EqualTo("carl"));
            Assert.That(map.Things[1].ContainsKey("sequence"), Is.False);
            Assert.That(map.Things[2].ContainsKey("sequence"), Is.False);
        }

        [Test]
        public void TheWorldHasItsWords()
        {
            Level level = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(new WrittenMap().With("classname", "worldspawn", "message", "The harbour"), new Arrival());

            Assert.That(level.Find(0).Words["message"], Is.EqualTo("The harbour"));
        }

        [Test]
        public void AMemberLosesTheNameTheMapGives()
        {
            Entity entity = Enter("classname", "hero", "targetname", "herbert", "message", "hello");

            Assert.That(entity.Words.ContainsKey("targetname"), Is.False);
            Assert.That(entity.Words["message"], Is.EqualTo("hello"));
        }

        [Test]
        public void AMemberHasTheEntryOfItsKind() =>
            Assert.That(Enter("classname", "hero").Words["sequence"], Is.EqualTo("7:1"));

        [Test]
        public void AMemberKeepsTheEntryOfTheMap() =>
            Assert.That(Enter("classname", "hero", "sequence", "8:3").Words["sequence"], Is.EqualTo("8:3"));

        [Test]
        public void OthersKeepTheirNameAndGetNoEntry()
        {
            Entity entity = Enter("classname", "clerk", "targetname", "carl");

            Assert.That(entity.Words["targetname"], Is.EqualTo("carl"));
            Assert.That(entity.Words.ContainsKey("sequence"), Is.False);
        }

        [TestCase("func_door")]
        [TestCase("func_door_rotating")]
        public void ADoorWithNeitherNameNorEntryGetsTheEntryOfAllDoors(string door) =>
            Assert.That(Enter("classname", door, "model", "*1").Words["sequence"], Is.EqualTo("9999:9999"));

        [Test]
        public void ADoorWithANameGetsNoEntry() =>
            Assert.That(
                Enter("classname", "func_door", "model", "*1", "targetname", "gate").Words.ContainsKey("sequence"),
                Is.False);

        [Test]
        public void ADoorKeepsItsEntry() =>
            Assert.That(
                Enter("classname", "func_door", "model", "*1", "sequence", "8:3").Words["sequence"], Is.EqualTo("8:3"));

        private static Entity Enter(params string[] words) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(new WrittenMap().With(words), new Arrival()).Find(2);
    }
}

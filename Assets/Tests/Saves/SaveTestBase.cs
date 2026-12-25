using NUnit.Framework;
using Overdue.Levels;
using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>What the tests of saves have in common.</summary>
    internal abstract class SaveTestBase
    {
        protected PartsForSaves Parts { get; private set; }

        [SetUp]
        public void SetUpParts() => Parts = new PartsForSaves();

        protected ISave Read(WrittenSave save) => SavesUnderTest.Create(Parts).Read(save.File());

        /// <summary>The level of a save with these entities beside the world and the leader.</summary>
        protected Level LevelOf(SavedMap map, params WrittenEntity[] entities) =>
            Read(new WrittenSave(map).With(entities)).Level(map);

        /// <summary>A single entity with the number 2, for which the map has a thing of these words.</summary>
        protected Entity Only(WrittenEntity entity, params string[] words) =>
            LevelOf(new SavedMap().With(words), entity).Find(2);

        /// <summary>The same for one that the map does not have.</summary>
        protected Entity OnlyMade(WrittenEntity entity) => LevelOf(new SavedMap(), entity).Find(2);

        protected static string Word(Entity entity, string key) =>
            entity.Words.TryGetValue(key, out string text) ? text : null;
    }
}

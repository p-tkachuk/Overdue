using System;
using Overdue.Levels;
using Overdue.Saves;

namespace Overdue.Tests
{
    /// <summary>What the tests of the second piece have in common: a save is read, something changes, and it is written.</summary>
    internal abstract class WriteTestBase : SaveTestBase
    {
        /// <summary>What the last one of these tests has read and written, for the bytes that were there before.</summary>
        protected WrittenSave Before { get; private set; }

        protected UnpackedSave Written(SavedMap map, WrittenSave save, Action<Level> change)
        {
            Before = save;
            ISaves saves = SavesUnderTest.Create(Parts);
            ISave read = saves.Read(save.File());
            Level level = read.Level(map);
            change(level);
            return new UnpackedSave(saves.Write(read.Story(), level, read.Comment));
        }

        /// <summary>The level of a save with nothing in it but the world and the leader.</summary>
        protected UnpackedSave Written(Action<Level> change)
        {
            var map = new SavedMap();
            return Written(map, new WrittenSave(map), change);
        }

        /// <summary>A single entity, with the number 2, for which the map has a thing of these words.</summary>
        protected UnpackedSave.SavedNumbers Changed(WrittenEntity entity, Action<Entity> change, params string[] words)
        {
            SavedMap map = new SavedMap().With(words);
            return Written(map, new WrittenSave(map).With(entity), level => change(level.Find(2))).Entity(2);
        }

        /// <summary>The same for one of the class "crate", which has a kind and is no body.</summary>
        protected UnpackedSave.SavedNumbers ChangedCrate(Action<Entity> change, Action<WrittenEntity> write = null)
        {
            var crate = new WrittenEntity(2, "crate");
            write?.Invoke(crate);
            return Changed(crate, change, "classname", "crate");
        }

        /// <summary>The bytes that the entity 2 had before.</summary>
        protected byte[] Old => Before.Entities[2].Bytes;
    }
}

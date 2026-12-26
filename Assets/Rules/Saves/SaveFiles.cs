using Overdue.Animations;
using Overdue.Collision;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>Reads and writes the game's save files. It keeps nothing of them.</summary>
    public sealed class SaveFiles : ISaves
    {
        private readonly LevelMaker levels;
        private readonly SaveWriter writer;
        private readonly StoryParts parts;

        /// <param name="kinds">Asked for the kinds of all that is in a save.</param>
        /// <param name="lights">Asked for the lamp of the world.</param>
        /// <param name="weathers">Asked for the weather that a map begins with.</param>
        /// <param name="collision">Asked for the space of a level that is made.</param>
        /// <param name="animations">Asked for the names and the numbers of sequences.</param>
        /// <param name="keys">Asked for what the keys do when a save is written.</param>
        /// <param name="texts">Asked for the table of what can happen in a level.</param>
        /// <param name="records">Asked for the classes of the party's members.</param>
        /// <param name="bugs">Reads and writes the box of bugs.</param>
        /// <param name="devices">Asked to complete the devices of a story before it is written.</param>
        public SaveFiles(
            IKinds kinds, IModelLights lights, IWeathers weathers, ICollision collision, IAnimations animations,
            IKeys keys, IGameTexts texts, IGameRecords records, IBugs bugs, IDevices devices)
        {
            var entities = new EntityMaker(kinds, animations);
            var lamps = new WorldLamp(lights);
            parts = new StoryParts(bugs);
            levels = new LevelMaker(entities, lamps, weathers, collision, new Companions(records));
            writer = new SaveWriter(
                new EnteredLevel(texts), new EntitiesWriter(entities, lamps, animations), new LevelWriter(keys),
                parts, devices);
        }

        public ISave Read(byte[] file) => new SaveFile(new SaveContents(Packing.Unpack(file), parts), levels);

        public byte[] Write(Story story, Level level, string comment) => writer.Write(story, level, comment);
    }
}

using System.Collections.Generic;
using Overdue.Animations;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Writes the blocks of all entities of a level.</summary>
    internal sealed class EntitiesWriter
    {
        private readonly EntityMaker entities;
        private readonly WorldLamp lamps;
        private readonly ActWriter acts;

        public EntitiesWriter(EntityMaker entities, WorldLamp lamps, IAnimations animations)
        {
            this.entities = entities;
            this.lamps = lamps;
            acts = new ActWriter(animations);
        }

        /// <param name="texts">What the first of the level's blocks says.</param>
        /// <param name="blocks">Get the names of new sounds, and what is about the leader.</param>
        /// <returns>
        /// The blocks of each entity that is in the file, by its number: its own, and then that about how it walks.
        /// </returns>
        public IReadOnlyDictionary<int, byte[]> Write(Level level, SavedTexts texts, LevelBlocks blocks)
        {
            var corners = new SavedCorners(blocks.Find(BlockKinds.CORNERS).Value);
            var trainCorners = new TrainCorners(level);
            var deeds = new Deeds(blocks.Has(BlockKinds.OLDER_DEEDS) && !blocks.Has(BlockKinds.DEEDS));
            var reader = new EntityReader(level, entities, corners, trainCorners);
            var hums = new HumWriter(new SoundNames(blocks, texts));
            var movers = new MoverWriter(level, deeds, trainCorners);
            var walkers = new WalkWriter(level, corners);
            var leaders = new LeaderWriter(level, blocks);
            var written = new SortedDictionary<int, byte[]>();
            foreach (Entity entity in level.Entities)
            {
                byte[] own = BlocksOf(entity);
                if (own == null)
                {
                    continue;
                }

                SavedEntity saved = SavedEntity.Of(own);
                var now = (byte[])own.Clone();
                written.Add(entity.Number, now);
                if (entity.Number == SaveContents.WORLD)
                {
                    lamps.Write(level, saved, new Draft(now, Block.HEAD_SIZE));
                    continue;
                }

                var change = new EntityChange(entity, reader.Read(entity, saved), saved, now);
                bool isLeader = entity == level.Leader;
                EntityWriter.Write(change, isLeader, deeds);
                WordWriter.Write(change);
                acts.Write(change);
                movers.Write(change);
                walkers.Write(change, isLeader && leaders.IsAnother);
                leaders.Write(change);
                if (!MoverWriter.IsHeardOnWay(change.Class))
                {
                    hums.Write(change);
                }
            }

            return written;
        }

        // Null for one that was made since the level was read: it is left out, as it has none to go by.
        private static byte[] BlocksOf(Entity entity) => entity.Unread;
    }
}

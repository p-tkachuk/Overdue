using System;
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
        /// <param name="camera">For a level that comes from no save; null for any other.</param>
        /// <returns>
        /// The blocks of each entity that is in the file, by its number: its own, and then that about how it walks.
        /// </returns>
        public IReadOnlyDictionary<int, byte[]> Write(
            Level level, SavedTexts texts, LevelBlocks blocks, EnteredCamera camera)
        {
            var corners = new SavedCorners(blocks.Find(BlockKinds.CORNERS).Value);
            var trainCorners = new TrainCorners(level);
            var deeds = new Deeds(blocks.Has(BlockKinds.OLDER_DEEDS) && !blocks.Has(BlockKinds.DEEDS));
            var reader = new EntityReader(level, entities, corners, trainCorners);
            var sounds = new SoundNames(blocks, texts);
            var maker = new NewEntityMaker(level, deeds, sounds);
            var hums = new HumWriter(sounds);
            var movers = new MoverWriter(level, deeds, trainCorners);
            var walkers = new WalkWriter(level, corners);
            var talkers = new TalkWriter(level);
            var leaders = new LeaderWriter(level, blocks);
            var written = new SortedDictionary<int, byte[]>();
            foreach (Entity entity in level.Entities)
            {
                if (!EntitiesInFile.Has(entity))
                {
                    continue;
                }

                // What is new is made as it is at rest, and is written like all others then.
                bool isNew = entity.Unread == null;
                byte[] own = isNew ? Make(entity, maker, camera != null) : entity.Unread;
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
                EntityWriter.Write(change, isLeader, deeds, level.Lamp);
                if (!isNew)
                {
                    WordWriter.Write(change);
                    TalkWriter.WriteYawAtHome(change);
                }

                acts.Write(change);
                SavedRest.Write(change);
                movers.Write(change);
                talkers.Write(change);
                walkers.Write(change, isLeader && leaders.IsAnother);
                leaders.Write(change);
                if (!MoverWriter.IsHeardOnWay(change.Class))
                {
                    hums.Write(change);
                }
            }

            foreach (Entity entity in camera?.Entities ?? Array.Empty<Entity>())
            {
                // Nothing goes on with them, so that there is nothing to lay over their blocks.
                written.Add(entity.Number, maker.Make(entity));
            }

            return written;
        }

        /// <param name="isEntered">Whether the level comes from no save.</param>
        private static byte[] Make(Entity entity, NewEntityMaker maker, bool isEntered)
        {
            if (entity.Number == SaveContents.WORLD)
            {
                return EnteredWorld.Make(entity);
            }

            byte[] blocks = maker.Make(entity);
            if (isEntered && entity.Number == SaveContents.FIRST_OF_PARTY)
            {
                EnteredFirst.Write(entity, blocks);
            }

            return blocks;
        }
    }
}

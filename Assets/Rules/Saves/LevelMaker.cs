using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>Makes the level of a save, in which all goes on from where it was.</summary>
    internal sealed class LevelMaker
    {
        private readonly EntityMaker entities;
        private readonly WorldLamp lamps;
        private readonly IWeathers weathers;
        private readonly ICollision collision;
        private readonly Companions companions;

        public LevelMaker(
            EntityMaker entities, WorldLamp lamps, IWeathers weathers, ICollision collision, Companions companions)
        {
            this.entities = entities;
            this.lamps = lamps;
            this.weathers = weathers;
            this.collision = collision;
            this.companions = companions;
        }

        /// <exception cref="InvalidDataException">The map is not that of the save.</exception>
        public Level Make(SaveContents save, IMap map)
        {
            FormatGuard.Require(MapNumber.Of(map.ThingsText) == save.MapNumber, "The save was made in another map.");
            var level = new Level(map)
            {
                Ticks = save.Ticks,
                Music = save.Music,
                Weather = weathers.Of(map),
                Lamp = lamps.Read(map, save.Entities[0]),
                IsSeenFromHisEyes = SavedView.IsFromHisEyes(save.Blocks.Find(BlockKinds.CAMERA)),
            };
            level.Lights.Step = level.Ticks;
            foreach (Piece block in save.Blocks.OfLevel)
            {
                level.Unread.Add(block.Copy());
            }

            foreach (string scene in save.Scenes)
            {
                level.AmbientScenes.Add(scene);
            }

            AddEntities(level, save);
            if (save.Blocks.Find(BlockKinds.CORNERS) == null)
            {
                AddWalks(level);
            }

            SavedPlumes.Read(level, save.Blocks.Find(BlockKinds.PLUMES));
            SetGoing(level, save);
            Switches.Read(level, save.Texts);
            companions.Put(level, save.Story.MakeParty());
            level.Space = collision.Enter(level);
            return level;
        }

        // A save without a table of corners says of nobody how he walks, and the first program would walk nobody. So
        // the level gets the table, and everybody what he has when he is new, for the next save.
        private static void AddWalks(Level level)
        {
            level.Unread.Add(new EnteredCorners(level).Make());
            foreach (Entity entity in level.Entities)
            {
                bool hasNone = entity.Unread != null && entity.Unread.Length == Block.HEAD_SIZE + EntityPlaces.SIZE;
                if (hasNone && NewWalk.IsFor(entity.Kind))
                {
                    entity.Unread = entity.Unread.Concat(NewWalk.Make(entity)).ToArray();
                }
            }
        }

        // All have to be there before any is set going, as some go by others.
        private static void SetGoing(Level level, SaveContents save)
        {
            var movers = new MoverMaker(level, new TrainCorners(level));
            var walkers = new WalkMaker(level, save.Corners);
            var talkers = new TalkReader(level);
            foreach (SavedEntity saved in save.Entities)
            {
                Entity entity = level.Find(saved.Number);
                entity.Mover = movers.Make(entity, saved);
                entity.Walk = walkers.Make(entity, saved.Walk);
                talkers.Read(entity, saved.Walk);
            }
        }

        private void AddEntities(Level level, SaveContents save)
        {
            IReadOnlyList<IReadOnlyDictionary<string, string>> things = level.Map.Things;
            IReadOnlyDictionary<int, int> found = new ThingFinder(things).Find(save.Entities);
            foreach (SavedEntity saved in save.Entities)
            {
                IReadOnlyDictionary<string, string> words;
                if (saved.Number == SaveContents.WORLD)
                {
                    words = things[0];
                }
                else
                {
                    words = found.TryGetValue(saved.Number, out int thing)
                        ? EntityWords.Of(saved, things[thing]) : EntityWords.Of(saved);
                }

                Entity entity = entities.Make(level, saved, words);
                if (saved.Number == save.Leader)
                {
                    level.Leader = entity;
                }

                // These go on as fast as they went. Who moves the others works it out again.
                if (entity == level.Leader || entity.Kind?.Nature == Nature.Flyer)
                {
                    entity.Velocity = saved.Three(EntityPlaces.VELOCITY);
                }
            }
        }
    }
}

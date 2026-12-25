using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Saves
{
    /// <summary>Makes the level of a save, in which all goes on from where it was.</summary>
    internal sealed class LevelMaker
    {
        private readonly EntityMaker entities;
        private readonly IModelLights lights;
        private readonly IWeathers weathers;
        private readonly ICollision collision;

        public LevelMaker(EntityMaker entities, IModelLights lights, IWeathers weathers, ICollision collision)
        {
            this.entities = entities;
            this.lights = lights;
            this.weathers = weathers;
            this.collision = collision;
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
                Lamp = lights.LampOf(WorldNow(map.Things[0], save.Entities[0])),
            };
            level.Lights.Step = level.Ticks;
            foreach (Piece block in save.Blocks.OfLevel)
            {
                level.Unread.Add(block.Copy());
            }

            AddEntities(level, save);
            SetGoing(level, save);
            Switches.Read(level, save.Lamps);
            level.Space = collision.Enter(level);
            return level;
        }

        // What the map writes about the world, with the light of its lamp as somebody may have changed it since.
        private static IReadOnlyDictionary<string, string> WorldNow(
            IReadOnlyDictionary<string, string> world, in SavedEntity saved)
        {
            Dictionary<string, string> words = world.Copy();
            Replace(words, WordKeys.COLOR, saved.Three(EntityPlaces.LIGHTING_COLOR));
            Replace(words, WordKeys.ANGLES, saved.Three(EntityPlaces.ANGLES));
            return words;
        }

        private static void Replace(IDictionary<string, string> words, string key, Vector3 now)
        {
            if (now != Vector3.Zero)
            {
                words[key] = Words.Write(now);
            }
        }

        // All have to be there before any is set going, as some go by others.
        private static void SetGoing(Level level, SaveContents save)
        {
            var movers = new MoverMaker(level);
            var walkers = new WalkMaker(level, save.Corners);
            foreach (SavedEntity saved in save.Entities)
            {
                Entity entity = level.Find(saved.Number);
                entity.Mover = movers.Make(entity, saved);
                entity.Walk = walkers.Make(entity, saved.Walk);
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
                    // He alone goes on as fast as he went. Who moves the others works it out again.
                    level.Leader = entity;
                    entity.Velocity = saved.Three(EntityPlaces.VELOCITY);
                }
            }
        }
    }
}

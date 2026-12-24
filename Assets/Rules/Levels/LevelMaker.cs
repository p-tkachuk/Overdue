using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>
    /// Makes a level from what its map writes, as it stands when somebody enters, and those who come into it later.
    /// </summary>
    public sealed class LevelMaker : ILevels
    {
        private const int WORLD = 0;
        private const int LEADER = 1;
        private const int FIRST_THING = 2;

        private readonly IKinds kinds;
        private readonly IModelLights lights;
        private readonly IWeathers weathers;
        private readonly ICollision collision;

        public LevelMaker(IKinds kinds, IModelLights lights, IWeathers weathers, ICollision collision)
        {
            this.kinds = kinds;
            this.lights = lights;
            this.weathers = weathers;
            this.collision = collision;
        }

        public Level Enter(IMap map, Arrival arrival)
        {
            IReadOnlyDictionary<string, string> world = WordsOfWorld(map);
            var level = new Level(map) { Weather = weathers.Of(map), Lamp = lights.LampOf(world) };
            level.Add(WORLD, world).Hum = Sounds.HumOf(world, MapClasses.NameOf(world));
            AddLeader(level, arrival.Leader);
            AddThings(level, arrival);
            FirstPlaces.PutAll(level);

            level.Space = collision.Enter(level);
            PutOnGround(level);
            LetLeaderIn(level, arrival.Entrance);
            return level;
        }

        public Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles,
            ISpace ground = null)
        {
            string name = MapClasses.NameOf(EntityWords.Copy(words));
            EntityKind kind = FindKind(name);
            if (kind == null && name != MapClasses.CORNER)
            {
                return null;
            }

            Entity entity = level.Add(EntityWords.OfNew(words, kind), kind);
            if (kind == null)
            {
                PlainThings.Give(entity, name);
            }
            else
            {
                new KindLook(lights, level.Lamp).Give(entity);
            }

            entity.PutAt(place, angles);
            if (ground != null && Ground.IsFor(entity))
            {
                new Ground(ground).PutNewDown(entity);
            }

            return entity;
        }

        // Only a broken map does not even have a world.
        private static IReadOnlyDictionary<string, string> WordsOfWorld(IMap map) =>
            map.Things.Count > WORLD ? map.Things[WORLD] : new Dictionary<string, string>();

        private static bool IsConditionMet(
            IReadOnlyDictionary<string, string> words, Func<string, float> variable)
        {
            string condition = words.Read(MapKeys.CONDITION);
            return condition == null || Condition.IsMet(condition, variable);
        }

        private static void PutOnGround(Level level)
        {
            var ground = new Ground(level.Space);
            foreach (Entity entity in level.Entities)
            {
                if (entity == level.Leader)
                {
                    continue;
                }

                if (Ground.IsFor(entity))
                {
                    ground.PutDown(entity);
                }
                else if (MapClasses.IsStart(MapClasses.NameOf(entity.Words)))
                {
                    ground.PutStartDown(entity);
                }
            }
        }

        // Only now is he in somebody's way.
        private static void LetLeaderIn(Level level, string entrance)
        {
            if (level.Leader == null)
            {
                return;
            }

            Entity start = Starts.Find(level, entrance);
            if (start != null)
            {
                level.Leader.PutAt(start.Place, start.Angles);
            }

            level.Leader.Stops = Stops.Box;
        }

        private EntityKind FindKind(string name) => name == null ? null : kinds.Find(name);

        // Nobody meets him yet, wherever he stands.
        private void AddLeader(Level level, string name)
        {
            EntityKind kind = FindKind(name);
            if (kind != null)
            {
                level.Leader = level.Add(LEADER, EntityWords.OfLeader(name, kind), kind);
                new KindLook(lights, level.Lamp).Give(level.Leader);
                level.Leader.Stops = Stops.Nothing;
            }
        }

        // The numbers go up by one for each that is there. Who is left out takes none.
        private void AddThings(Level level, Arrival arrival)
        {
            var gone = new GoneFromMap(arrival.Gone, level.Map.Name);
            var state = new FirstState(level, lights);
            IReadOnlyList<IReadOnlyDictionary<string, string>> things = level.Map.Things;
            int number = FIRST_THING;
            for (int index = WORLD + 1; index < things.Count; index++)
            {
                IReadOnlyDictionary<string, string> words = things[index];
                string name = MapClasses.NameOf(words);
                EntityKind kind = FindKind(name);
                if (name == null || (kind == null && !MapClasses.AreOfUse(name, words))
                    || !IsConditionMet(words, arrival.Variable) || gone.Has(words))
                {
                    continue;
                }

                state.Give(level.Add(number++, EntityWords.Of(words, name, kind), kind), name);
                if (name == MapClasses.LIFT)
                {
                    state.Give(level.Add(number++, MapClasses.WordsOfLiftZone()), MapClasses.LIFT_ZONE);
                }
            }
        }
    }
}

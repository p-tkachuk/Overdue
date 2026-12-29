using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What the tests of the fourth piece have in common: a level that was entered, and comes from no save.</summary>
    internal abstract class EnteredTestBase : SaveTestBase
    {
        protected const uint ENGINE = 0, GAME = 1, WALKS = 772845304, MUSIC = 1228461089, VIEW = 73834835, WINDOWS = 1253,
            SCENES = 92939792;

        /// <summary>What an entity has where it names none.</summary>
        protected const int NOBODY = 16777215;

        protected static readonly Vector3 PLACE = new Vector3(100f, 200f, 300f);

        /// <summary>
        /// The level of a map as it is entered: the world, a member who leads, and all things of the map from the number 2
        /// on, each at 0 0 0 whatever its "origin" says.
        /// </summary>
        protected Level Enter(SavedMap map, long ticks = 500)
        {
            var level = new Level(map)
            {
                Ticks = ticks,
                Lamp = Parts.Lights.LampOf(map.Things[0]),
                Weather = Parts.Weathers.Of(map),
            };
            level.Add(0, map.Things[0]);
            level.Leader = level.Add(1, Words("classname", "member"), Parts.Kinds.Find("member"));
            level.Leader.Walk = new WalkState();
            level.Leader.PutAt(PLACE, new Vector3(0f, 90f, 0f));
            for (int index = 1; index < map.Things.Count; index++)
            {
                level.Add(index + 1, map.Things[index], Parts.Kinds.Find(map.Things[index]["classname"]));
            }

            return level;
        }

        protected UnpackedSave Written(Level level, Story story = null, string comment = "New") =>
            new UnpackedSave(SavesUnderTest.Create(Parts).Write(story ?? new Story(), level, comment));

        /// <summary>The save of a map as it is entered, after something was done in it.</summary>
        protected UnpackedSave Written(SavedMap map, Action<Level> change = null)
        {
            Level level = Enter(map);
            change?.Invoke(level);
            return Written(level);
        }

        protected static Dictionary<string, string> Words(params string[] words) => Enumerable.Range(0, words.Length / 2)
            .ToDictionary(index => words[index * 2], index => words[index * 2 + 1], StringComparer.OrdinalIgnoreCase);
    }
}

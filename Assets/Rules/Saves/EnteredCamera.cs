using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// The three entities that the first program keeps for its camera, and does not find its way without. The level does
    /// not have them, and they are only made for a file.
    /// </summary>
    internal sealed class EnteredCamera
    {
        private const string CAMERA = "AnoxCam";
        private const string LOOKS_FROM = "_dummy_from";
        private const string LOOKS_TO = "_dummy_to";

        private const float ABOVE_LEADER = 100f;

        // The block about how it looks, and where that has what.
        private const int SIZE = 2300;
        private const int IN_USE = 0;
        private const int FOLLOWS = 2100;
        private const int THE_FOLLOWING = 2;
        private const int LEADER = 2196;
        private const int LEADER_HEIGHT = 2256;
        private static readonly int[] PLACES = { 2104, 2140 };
        private static readonly int[] ANGLES = { 2116, 2152 };
        private static readonly int[] NUMBERS = { 2176, 2180, 2184 };

        // What is the same in every save. Nobody knows what each of them says.
        private static readonly (int At, float Number)[] ALWAYS =
        {
            (2200, 0.8f), (2204, 0.25f), (2208, 0.05f), (2212, 0.05f), (2216, 2f), (2220, 150f), (2224, 180f),
            (2236, 64f), (2240, 16f), (2248, 400f), (2252, 5f), (2272, 1f), (2276, 90f), (2280, 90f), (2284, 50f),
            (2288, 50f),
        };

        // How high above his feet a leader is looked at. Two are not as tall as the others.
        private const float USUAL_HEIGHT = 72f;
        private static readonly (string Kind, float Height)[] HEIGHTS =
        {
            ("character_pal", 42f), ("character_paco", 92f),
        };

        private readonly Entity leader;

        /// <param name="level">It is not changed.</param>
        public EnteredCamera(Level level)
        {
            leader = level.Leader;

            // Entities are only made in a level. Nobody else ever sees this one.
            var aside = new Level(level.Map);
            int before = level.Entities.Select(entity => entity.Number).DefaultIfEmpty(-1).Max();
            Entities = new[] { CAMERA, LOOKS_FROM, LOOKS_TO }.Select((name, index) => aside.Add(
                before + index + 1, new Dictionary<string, string> { [WordKeys.CLASS] = name })).ToArray();
            if (leader != null)
            {
                Entities[0].PutAt(
                    leader.Place + new Vector3(0f, 0f, ABOVE_LEADER), new Vector3(0f, leader.Angles.Y, 0f));
            }
        }

        /// <summary>In the order of their numbers, the camera itself first.</summary>
        public IReadOnlyList<Entity> Entities { get; }

        /// <summary>The number of the camera itself.</summary>
        public int Number => Entities[0].Number;

        /// <returns>The block about how it looks, with its head.</returns>
        public byte[] MakeView()
        {
            byte[] block = BlockBuilder.Empty(BlockKinds.CAMERA, SIZE);
            var draft = new Draft(block, Block.HEAD_SIZE);
            draft.Whole(IN_USE, 1);
            draft.Whole(FOLLOWS, THE_FOLLOWING);
            Array.ForEach(PLACES, at => draft.Three(at, Entities[0].Place));
            Array.ForEach(ANGLES, at => draft.Three(at, Entities[0].Angles));
            for (int index = 0; index < NUMBERS.Length; index++)
            {
                draft.Whole(NUMBERS[index], Entities[index].Number);
            }

            draft.Whole(LEADER, leader?.Number ?? 0);
            foreach ((int at, float number) in ALWAYS)
            {
                draft.Number(at, number);
            }

            draft.Number(LEADER_HEIGHT, HeightOf(leader?.Kind));
            return block;
        }

        private static float HeightOf(EntityKind kind)
        {
            foreach ((string name, float height) in HEIGHTS)
            {
                if (kind != null && Classes.Is(kind.Name, name))
                {
                    return height;
                }
            }

            return USUAL_HEIGHT;
        }
    }
}

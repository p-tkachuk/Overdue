using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>The parts of the program that bodies and what they carry come from, whichever battle it is.</summary>
    internal sealed class BodyMakers
    {
        private readonly ILevels levels;

        public BodyMakers(
            ILevels levels, IKinds kinds, IGameRecords records, IThings things, IHands hands, Action<string> log)
        {
            this.levels = levels;
            Kinds = kinds;
            Records = records;
            Things = things;
            Hands = hands;
            Log = log;
        }

        public IKinds Kinds { get; }

        public IGameRecords Records { get; }

        public IThings Things { get; }

        public IHands Hands { get; }

        /// <summary>Gets a line for each trouble.</summary>
        public Action<string> Log { get; }

        /// <summary>Makes somebody or something of a class, just at a place and not on the ground below it.</summary>
        /// <returns>Null when nothing can be made of it.</returns>
        public Entity Make(Level level, string className, Vector3 place, Vector3 angles)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [BodyWords.CLASS] = className,
            };
            return levels.Make(level, words, place, angles);
        }
    }
}

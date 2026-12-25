using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Basics;
using Overdue.Chance;
using Overdue.Levels;

namespace Overdue.Particles
{
    /// <summary>Who sprays, by the way that it comes out.</summary>
    internal enum SprayKind
    {
        /// <summary>One that somebody asked for: straight up from the entity.</summary>
        AskedFor,

        /// <summary>One that the map has, along the angles of its entity.</summary>
        Spew,

        /// <summary>One that the map has, straight down from the top of the box of its entity.</summary>
        Weather,
    }

    /// <summary>What a spray comes out of.</summary>
    internal sealed class SpraySource
    {
        private const string OFFSET_KEY = "offset";
        private const char BLANK = ' ';
        private const int AXES = 3;

        private readonly Vector3 offset;

        public SpraySource(Entity entity, SprayKind kind)
        {
            Entity = entity;
            Kind = kind;
            offset = kind == SprayKind.Spew ? OffsetOf(entity.Words) : Vector3.Zero;
        }

        public Entity Entity { get; }

        public SprayKind Kind { get; }

        /// <summary>How high the bottom of the box is, for one that has it.</summary>
        public float Bottom => Entity.Place.Z + Entity.Lowest.Z;

        /// <summary>Which way it sprays, 1 long.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public Vector3 WayAt(float share) => Kind switch
        {
            SprayKind.Spew => new Axes(Drawn.AnglesOf(Entity, share)).Ahead,
            SprayKind.Weather => -Vector3.UnitZ,
            _ => Vector3.UnitZ,
        };

        /// <summary>Where the next particle comes out.</summary>
        public Vector3 PlaceAt(float share, Dice dice)
        {
            Vector3 place = Drawn.PlaceOf(Entity, share) + offset;
            if (Kind != SprayKind.Weather)
            {
                return place;
            }

            Vector3 inBox = dice.Between(Entity.Lowest, Entity.Highest);
            return place + new Vector3(inBox.X, inBox.Y, Entity.Highest.Z);
        }

        private static Vector3 OffsetOf(IReadOnlyDictionary<string, string> words)
        {
            var numbers = new float[AXES];
            if (words.TryGetValue(OFFSET_KEY, out string text))
            {
                string[] fields = text.Split(new[] { BLANK }, StringSplitOptions.RemoveEmptyEntries);
                for (int axis = 0; axis < AXES && axis < fields.Length; axis++)
                {
                    numbers[axis] = (float)LeadingNumber.Of(fields[axis]);
                }
            }

            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }
    }
}

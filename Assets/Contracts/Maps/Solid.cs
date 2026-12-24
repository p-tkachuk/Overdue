using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// What a place is filled with. The numbers are those of the map's file; what is not named here may be set as well
    /// and means nothing to a move.
    /// </summary>
    [Flags]
    public enum Matter
    {
        None = 0,
        Solid = 1,

        /// <summary>Solid, but seen through.</summary>
        Window = 2,

        Slime = 0x10,
        Water = 0x20,

        /// <summary>Not solid: a grate, fog, or whatever else can be walked through.</summary>
        Mist = 0x40,

        /// <summary>Not seen. It keeps the player from places.</summary>
        PlayerFence = 0x10000,

        /// <summary>Not seen. It keeps characters from places.</summary>
        CharacterFence = 0x20000,

        /// <summary>Somebody's or something's box. No solid of a map has it.</summary>
        Somebody = 0x40000000,
    }

    /// <summary>
    /// A piece of a body: the space behind all of its sides, which has no hollows. It never changes. It stands where
    /// the map has the body.
    /// </summary>
    public sealed class Solid
    {
        public Solid(Matter matter, IReadOnlyList<SolidSide> sides)
        {
            Matter = matter;
            Sides = sides;
        }

        public Matter Matter { get; }

        /// <summary>
        /// Four or more. Some only touch an edge or a corner. The file adds such sides so that, for a box that stands
        /// upright beside the body as the map has it, looking at the sides is enough.
        /// </summary>
        public IReadOnlyList<SolidSide> Sides { get; }
    }

    /// <summary>
    /// A flat side of a solid. The solid lies where dot(Normal, place) is at most <see cref="Distance"/>.
    /// </summary>
    public readonly struct SolidSide
    {
        public SolidSide(Vector3 normal, float distance, string picture)
        {
            Normal = normal;
            Distance = distance;
            Picture = picture;
        }

        /// <summary>Of length 1, out of the solid.</summary>
        public Vector3 Normal { get; }

        public float Distance { get; }

        /// <summary>The name of its picture, such as "textures/bricks/wall"; null when it has none.</summary>
        public string Picture { get; }
    }
}

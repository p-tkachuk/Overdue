using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// The light on what stands in a map. May be asked from any thread. Kept by the part Models; asked by Levels for
    /// what a map writes about light, and by who draws somebody.
    /// </summary>
    public interface IModelLights
    {
        /// <summary>
        /// The lamp of a map, which shines on those whose class in the game's table has a lamp. The level holds it, as
        /// dialogs and scripts change it.
        /// </summary>
        /// <param name="world">What the map writes about the world: the first of its things.</param>
        Lamp LampOf(IReadOnlyDictionary<string, string> world);

        /// <summary>How a thing is lit by what the map writes about it.</summary>
        /// <param name="lamp">The lamp that shines on it; null for none.</param>
        Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp);

        /// <summary>
        /// The light on somebody. It is asked for once, and again when they have moved or turned or their lighting is
        /// another: so somebody who stands keeps the light they had when they came, whatever the lamps do since.
        /// </summary>
        /// <param name="atPlace">The light that the map has at <see cref="Stance.Place"/>.</param>
        /// <param name="lighting">How they are lit, as the level's record has it.</param>
        ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting);

        /// <summary>What the light makes of each place of a model.</summary>
        /// <param name="normals">Those of the model's pose.</param>
        /// <param name="colors">Gets as many colours: red, green and blue from 0 to 1.</param>
        void Shade(in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors);
    }

    /// <summary>How somebody is lit. The level's record has it, and maps, dialogs and scripts change it.</summary>
    public readonly struct Lighting
    {
        /// <summary>The <see cref="Number"/> of one who is lit by the map.</summary>
        public const int BY_MAP = 0;

        /// <summary>The <see cref="Number"/> of one who is lit by <see cref="Color"/>.</summary>
        public const int BY_COLOR = -1;

        /// <param name="number">
        /// <see cref="BY_MAP"/>, <see cref="BY_COLOR"/>, or how many thousandths of white they are lit by.
        /// </param>
        /// <param name="color">Red, green and blue; 1 is full, and more counts as that.</param>
        public Lighting(int number, Vector3 color, Lamp lamp)
        {
            Number = number;
            Color = color;
            Lamp = lamp;
        }

        public int Number { get; }

        public Vector3 Color { get; }

        /// <summary>The lamp that shines on them from one side, besides; null for none.</summary>
        public Lamp Lamp { get; }
    }

    /// <summary>A light that shines on somebody from one side.</summary>
    public sealed class Lamp
    {
        /// <param name="color">Red, green and blue; 1 is full, and more counts as that.</param>
        /// <param name="direction">The way from somebody to the lamp, in the map.</param>
        public Lamp(Vector3 color, Vector3 direction)
        {
            Color = color;
            Direction = direction;
        }

        public Vector3 Color { get; }

        public Vector3 Direction { get; }
    }

    /// <summary>The light that falls on a model.</summary>
    public readonly struct ModelLight
    {
        public ModelLight(Vector3 allAround)
            : this(allAround, Vector3.Zero, Vector3.Zero)
        {
        }

        /// <param name="toLamp">1 long, or nothing when no lamp shines.</param>
        /// <param name="own">Null for white.</param>
        public ModelLight(Vector3 allAround, Vector3 lamp, Vector3 toLamp, Vector3? own = null)
        {
            Own = own ?? Vector3.One;
            AllAround = allAround;
            Lamp = lamp;
            ToLamp = toLamp;
        }

        /// <summary>What falls on it from all sides: red, green and blue from 0 to 1.</summary>
        public Vector3 AllAround { get; }

        /// <summary>
        /// The same without what the map has at the place: white for somebody who is lit by the map, and what falls on
        /// them from all sides for the others.
        /// </summary>
        public Vector3 Own { get; }

        /// <summary>The colour of the lamp, from 0 to 1.</summary>
        public Vector3 Lamp { get; }

        /// <summary>
        /// The way to the lamp in the model's own space, before it is scaled or turned, which its normals are in too.
        /// </summary>
        public Vector3 ToLamp { get; }

        public bool HasLamp => ToLamp != Vector3.Zero;
    }
}

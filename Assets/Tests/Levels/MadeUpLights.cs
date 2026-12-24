using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>
    /// Lights that show what they were asked with: the lamp has the "sun" of the world as its red, and a lighting the
    /// "glow" of the thing as its number.
    /// </summary>
    internal sealed class MadeUpLights : IModelLights
    {
        public const string OF_WORLD = "sun";
        public const string OF_THING = "glow";

        public Lamp LampOf(IReadOnlyDictionary<string, string> world) =>
            new Lamp(new Vector3(Read(world, OF_WORLD), 0f, 0f), Vector3.UnitZ);

        public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
            new Lighting(Read(thing, OF_THING), Vector3.Zero, lamp);

        public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting) =>
            throw new NotSupportedException();

        public void Shade(in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors) =>
            throw new NotSupportedException();

        private static int Read(IReadOnlyDictionary<string, string> words, string key) =>
            words.TryGetValue(key, out string text) ? int.Parse(text) : 0;
    }
}

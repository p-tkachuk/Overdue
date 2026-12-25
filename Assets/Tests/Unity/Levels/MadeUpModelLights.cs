using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>
    /// The light on somebody, plainly: that of the place, or the colour, and that of the lamp by how far a normal turns
    /// to it.
    /// </summary>
    internal sealed class MadeUpModelLights : IModelLights
    {
        private const float RADIANS = MathF.PI / 180f;

        /// <summary>How often somebody's light was asked for, and where they stood the last time.</summary>
        public int Asked { get; private set; }

        public Vector3 LastPlace { get; private set; }

        public Lamp LampOf(IReadOnlyDictionary<string, string> world) => throw new NotSupportedException();

        public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
            throw new NotSupportedException();

        public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting)
        {
            Asked++;
            LastPlace = stance.Place;
            bool isByMap = lighting.Number == Lighting.BY_MAP;
            Vector3 allAround = isByMap ? atPlace : lighting.Color;
            if (lighting.Lamp == null)
            {
                return new ModelLight(allAround, Vector3.Zero, Vector3.Zero, isByMap ? Vector3.One : allAround);
            }

            // Only the yaw turns anybody in the tests with a lamp.
            var back = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -stance.Angles.Y * RADIANS);
            return new ModelLight(
                allAround, lighting.Lamp.Color,
                Vector3.Normalize(Vector3.Transform(lighting.Lamp.Direction, back)),
                isByMap ? Vector3.One : allAround);
        }

        public void Shade(in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors)
        {
            for (int at = 0; at < normals.Length; at++)
            {
                Vector3 lamp = light.Lamp * Math.Max(0f, Vector3.Dot(normals[at], light.ToLamp));
                Vector3 color = part switch
                {
                    PassLight.None => Vector3.One,
                    PassLight.Own => light.Own,
                    PassLight.WithoutLamp => light.AllAround,
                    PassLight.LampAlone => light.HasLamp ? lamp : light.AllAround,
                    _ => light.AllAround + lamp,
                };
                colors[at] = Vector3.Min(color, Vector3.One);
            }
        }
    }
}

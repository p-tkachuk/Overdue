using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>The light on what stands in a map: from all sides, and from a lamp.</summary>
    public sealed class ModelLights : IModelLights
    {
        private const string COLOR = "rgb";
        private const string NUMBER = "lighting";
        private const string ANGLES = "angles";
        private const string YAW = "angle";

        private const float THOUSANDTH = 0.001f;

        // Where the lamp is of a world that does not say it. It looks down, so the light comes from below.
        private static readonly Vector3 USUAL_ANGLES = new Vector3(45f, 120f, 0f);

        public Lamp LampOf(IReadOnlyDictionary<string, string> world)
        {
            if (!world.TryGetThree(COLOR, 1f, out Vector3 color))
            {
                color = new Vector3(world.Number("r", 1f), world.Number("g", 1f), world.Number("b", 1f));
            }

            if (!world.TryGetThree(ANGLES, 0f, out Vector3 angles))
            {
                angles = world.ContainsKey(YAW) ? new Vector3(0f, world.Number(YAW, 0f), 0f) : USUAL_ANGLES;
            }

            return new Lamp(color, Turning.Front(angles));
        }

        public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
            thing.TryGetThree(COLOR, 0f, out Vector3 color)
                ? new Lighting(Lighting.BY_COLOR, color, lamp)
                : new Lighting(Whole(thing.Number(NUMBER, Lighting.BY_MAP)), Vector3.Zero, lamp);

        public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting)
        {
            Vector3 allAround = Limited(lighting.Number switch
            {
                Lighting.BY_MAP => atPlace,
                Lighting.BY_COLOR => lighting.Color,
                _ => new Vector3(lighting.Number * THOUSANDTH),
            });
            // Whoever is lit by the map brings no light of their own.
            Vector3 own = lighting.Number == Lighting.BY_MAP ? Vector3.One : allAround;
            var withoutLamp = new ModelLight(allAround, Vector3.Zero, Vector3.Zero, own);
            if (lighting.Lamp == null)
            {
                return withoutLamp;
            }

            // The lamp stands off from the stance's place, and the model does so too.
            Vector3 way = lighting.Lamp.Direction - stance.Offset;
            float length = way.Length();
            if (!(length > 0f))
            {
                return withoutLamp;
            }

            Quaternion back = Quaternion.Conjugate(Turning.Of(stance.Angles));
            return new ModelLight(
                allAround, Limited(lighting.Lamp.Color), Vector3.Transform(way / length, back), own);
        }

        public void Shade(in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors)
        {
            colors = colors.Slice(0, normals.Length);
            if (part == PassLight.None)
            {
                colors.Fill(Vector3.One);
                return;
            }

            if (part == PassLight.Own)
            {
                colors.Fill(light.Own);
                return;
            }

            if (part == PassLight.WithoutLamp || !light.HasLamp)
            {
                colors.Fill(light.AllAround);
                return;
            }

            Vector3 allAround = part == PassLight.LampAlone ? Vector3.Zero : light.AllAround;
            float red = allAround.X, green = allAround.Y, blue = allAround.Z;
            float lampRed = light.Lamp.X, lampGreen = light.Lamp.Y, lampBlue = light.Lamp.Z;
            float toX = light.ToLamp.X, toY = light.ToLamp.Y, toZ = light.ToLamp.Z;

            // In single numbers, which are quick also where the runtime knows no vectors.
            for (int index = 0; index < normals.Length; index++)
            {
                Vector3 normal = normals[index];
                float share = normal.X * toX + normal.Y * toY + normal.Z * toZ;
                share = share > 0f ? share : 0f;
                colors[index] = new Vector3(
                    UpToOne(red + lampRed * share), UpToOne(green + lampGreen * share),
                    UpToOne(blue + lampBlue * share));
            }
        }

        private static float UpToOne(float color) => color < 1f ? color : 1f;

        // One that is too large for a whole number is still a large one.
        private static int Whole(double number) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, number));

        private static Vector3 Limited(Vector3 color) => Vector3.Max(Vector3.Zero, Vector3.Min(Vector3.One, color));
    }
}

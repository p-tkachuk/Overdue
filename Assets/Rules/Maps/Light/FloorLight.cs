using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>The light on what stands somewhere in a map: that of the floor below it, and of glows.</summary>
    internal sealed class FloorLight
    {
        // How far below a place a floor counts.
        private const double FARTHEST = 2048;

        private const float BRIGHTEST_SAMPLE = 255f;
        private const float DARKEST = 0.15f;

        // By this a glow's rest becomes brightness.
        private const float GLOW_MEASURE = 256f;

        private readonly MapFile map;
        private readonly LampPatterns lamps;
        private readonly FloorFinder floors;

        /// <param name="lights">The samples of each face of the file.</param>
        /// <exception cref="InvalidDataException">The map's tree is none.</exception>
        public FloorLight(MapFile map, IReadOnlyList<FaceLight> lights, LampPatterns lamps)
        {
            this.map = map;
            this.lamps = lamps;
            floors = new FloorFinder(map, lights);
        }

        /// <summary>The light at a place, as red, green and blue from 0 to 1.</summary>
        public Vector3 At(Vector3 place, Lights lights)
        {
            if (map.Light.Length == 0)
            {
                return Vector3.One;
            }

            Vector3 light = Vector3.Zero;
            if (floors.TryFind(place, FARTHEST, out FaceLight floor, out int sample))
            {
                light = LampsOn(floor, sample, lights);
            }

            for (int index = 0; index < lights.Glows.Count; index++)
            {
                Glow glow = lights.Glows[index];
                float rest = glow.Reach - Vector3.Distance(glow.Place, place);
                if (rest > 0)
                {
                    light += glow.Color * (rest / GLOW_MEASURE);
                }
            }

            return Vector3.Clamp(light, new Vector3(DARKEST), Vector3.One);
        }

        private Vector3 LampsOn(FaceLight floor, int sample, Lights lights)
        {
            if (!floor.HasSamples)
            {
                return Vector3.Zero;
            }

            ReadOnlySpan<byte> numbers = floor.Lamps;
            Span<float> strengths = stackalloc float[FaceLight.MOST_LAMPS];
            for (int lamp = 0; lamp < numbers.Length; lamp++)
            {
                strengths[lamp] = lamps.Strength(numbers[lamp], lights);
            }

            return floor.Sum(sample, strengths) / BRIGHTEST_SAMPLE;
        }
    }
}

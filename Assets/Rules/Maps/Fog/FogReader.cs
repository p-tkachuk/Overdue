using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>Makes the bodies of fog of a map.</summary>
    internal static class FogReader
    {
        private const string CLASS = "func_fog";
        private const string RED = "r";
        private const string GREEN = "g";
        private const string BLUE = "b";
        private const string FADE = "lighting";
        private const string MESSAGE = "message";

        private const float HUNDREDTHS = 100f;

        /// <returns>The fogs in the order of their bodies.</returns>
        public static IReadOnlyList<FogBody> Read(MapFile map)
        {
            var fogs = new SortedDictionary<int, FogBody>();
            var divider = new OutlineDivider();
            foreach (IReadOnlyDictionary<string, string> thing in map.Things)
            {
                if (ThingWords.HasBody(thing, CLASS, out int body) && body < map.Bodies.Length
                    && !fogs.ContainsKey(body) && FacesOf(map, body).Any(face => IsFog(map, face)))
                {
                    fogs.Add(body, Make(map, body, thing, divider));
                }
            }

            return fogs.Values.ToArray();
        }

        private static FogBody Make(
            MapFile map, int body, IReadOnlyDictionary<string, string> thing, OutlineDivider divider)
        {
            var message = new FogMessage(ThingWords.Get(thing, MESSAGE));
            FogSlope slope = SlopeOf(map, body, message.StrongestAt);
            var corners = new List<FogCorner>();
            var triangles = new List<int>();
            foreach (FileFace face in FacesOf(map, body).Where(face => IsFog(map, face)))
            {
                int first = corners.Count;
                corners.AddRange(face.Outline.Select(place => new FogCorner(place, slope.StrengthAt(place))));
                triangles.AddRange(divider.Divide(face.Outline).Select(corner => first + corner));
            }

            var color = new Vector3(NumberOf(thing, RED), NumberOf(thing, GREEN), NumberOf(thing, BLUE));
            return new FogBody(
                body, color, corners.ToArray(), triangles.ToArray(), NumberOf(thing, FADE) / HUNDREDTHS, message.Pulse);
        }

        // By all faces of the body, those too that are not fog.
        private static FogSlope SlopeOf(MapFile map, int body, char strongestAt)
        {
            var lowest = new Vector3(float.MaxValue);
            var highest = new Vector3(float.MinValue);
            foreach (Vector3 place in FacesOf(map, body).SelectMany(face => face.Outline))
            {
                lowest = Vector3.Min(lowest, place);
                highest = Vector3.Max(highest, place);
            }

            return new FogSlope(strongestAt, lowest, highest);
        }

        private static IEnumerable<FileFace> FacesOf(MapFile map, int body) =>
            new ArraySegment<FileFace>(map.Faces, map.Bodies[body].FirstFace, map.Bodies[body].FaceCount);

        private static bool IsFog(MapFile map, FileFace face)
        {
            uint flags = map.Finishes[face.Finish].Flags;
            return FinishFlags.Has(flags, FinishFlags.FOG) && !FinishFlags.Has(flags, FinishFlags.HIDDEN);
        }

        private static float NumberOf(IReadOnlyDictionary<string, string> thing, string key) =>
            Words.ToNumber(ThingWords.Get(thing, key).Trim());
    }
}

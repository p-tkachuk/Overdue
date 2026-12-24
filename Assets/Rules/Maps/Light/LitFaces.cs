using System.Collections.Generic;
using System.Linq;

namespace Overdue.Maps
{
    /// <summary>The faces of a map that have a lightmap, and which of them each lamp shines on.</summary>
    internal sealed class LitFaces
    {
        private const int NONE = -1;

        // For each face of the file its place in All.
        private readonly int[] places;

        /// <param name="faces">The faces that are drawn.</param>
        /// <param name="lights">The samples of each face of the file.</param>
        public LitFaces(MapFile map, IReadOnlyList<Face> faces, IReadOnlyList<FaceLight> lights)
        {
            All = faces.Where(face => face.LightWidth > 0)
                .Select(face => new LitFace(
                    face, lights[face.Number], map.Planes[map.Faces[face.Number].Plane]))
                .ToArray();
            Blocks = new LitFaceBlocks(All);
            places = Enumerable.Repeat(NONE, map.Faces.Length).ToArray();
            var facesOfLamps = new SortedDictionary<int, List<int>>();
            for (int place = 0; place < All.Length; place++)
            {
                places[All[place].Face.Number] = place;
                foreach (byte lamp in All[place].Light.Lamps)
                {
                    if (!facesOfLamps.TryGetValue(lamp, out List<int> facesOfLamp))
                    {
                        facesOfLamps.Add(lamp, facesOfLamp = new List<int>());
                    }

                    facesOfLamp.Add(place);
                }
            }

            Lamps = facesOfLamps.Keys.ToArray();
            FacesOfLamps = facesOfLamps.Values.Select(facesOfLamp => facesOfLamp.ToArray()).ToArray();
        }

        public LitFace[] All { get; }

        /// <summary>The same faces in blocks, for finding those near a place.</summary>
        public LitFaceBlocks Blocks { get; }

        /// <summary>The numbers of the lamps that shine on any face.</summary>
        public int[] Lamps { get; }

        /// <summary>
        /// For each of <see cref="Lamps"/> the places in <see cref="All"/> of the faces it shines on.
        /// </summary>
        public int[][] FacesOfLamps { get; }

        /// <summary>Finds a face with a lightmap by its number in the file.</summary>
        /// <returns>Whether it is one.</returns>
        public bool TryFind(int number, out LitFace face)
        {
            int place = number >= 0 && number < places.Length ? places[number] : NONE;
            face = place == NONE ? null : All[place];
            return face != null;
        }
    }
}

using System.Collections.Generic;
using System.IO;

namespace Overdue.Maps
{
    /// <summary>Makes the faces that are drawn from the tables of a map's file.</summary>
    internal static class FaceReader
    {
        /// <param name="lights">The samples of each face of the file.</param>
        /// <returns>The faces in the order of the file.</returns>
        /// <exception cref="InvalidDataException">The map is damaged.</exception>
        public static IReadOnlyList<Face> Read(MapFile map, FaceLooks looks, IReadOnlyList<FaceLight> lights)
        {
            var faces = new List<Face>();
            var bodies = new FaceBodies(map);
            var cutter = new WaterCutter();
            var divider = new OutlineDivider();
            for (int number = 0; number < map.Faces.Length; number++)
            {
                FileFace face = map.Faces[number];
                int body = bodies.BodyOf(number);
                FaceLook look = looks.Get(face.Finish, bodies.KindOf(body));
                if (look == null)
                {
                    continue;
                }

                FileFinish finish = map.Finishes[face.Finish];
                FaceLight light = lights[number];
                bool isLit = look.IsLit && light.HasSamples;
                var shape = new FaceShape(finish, isLit ? light.Grid : null);
                if (look.Surface.IsWater)
                {
                    shape.AddPieces(cutter.Cut(face.Outline));
                }
                else
                {
                    shape.AddOutline(face.Outline, divider.Divide(face.Outline));
                }

                faces.Add(new Face(
                    number, body, look.Surface, shape.Corners, shape.Triangles, FaceShape.Middle(face.Outline),
                    isLit ? light.Width : 0, isLit ? light.Height : 0));
            }

            return faces;
        }
    }
}

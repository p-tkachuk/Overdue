using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Maps;
using Overdue.Play;

namespace Overdue.Tools.Inspection
{
    /// <summary>Makes the shapes of the items of a level.</summary>
    internal sealed class ShapeMaker
    {
        private readonly Parts parts;

        // The faces that are drawn of each body, as triangles.
        private readonly Dictionary<int, Vector3[][]> bodies;

        public ShapeMaker(IMap map, Parts parts)
        {
            this.parts = parts;
            bodies = map.Faces.Where(face => face.Body > 0).GroupBy(face => face.Body)
                .ToDictionary(body => body.Key, body => body.SelectMany(TrianglesOf).ToArray());
        }

        public ItemShape Make(SceneItem item) => item.Form switch
        {
            ItemForm.Model => ModelShape.Of(item, parts.ModelFiles, parts.Models) ?? (ItemShape)new PointShape(item),
            ItemForm.Body when bodies.TryGetValue(item.Entity.Look.Body, out Vector3[][] faces) =>
                StandingShape.OfBody(item, faces),
            ItemForm.Volume when item.Faces.Count > 0 => StandingShape.OfVolume(item, item.IsDrawn),
            _ => new PointShape(item),
        };

        private static IEnumerable<Vector3[]> TrianglesOf(Face face)
        {
            IReadOnlyList<int> corners = face.Triangles;
            for (int first = 0; first + 2 < corners.Count; first += 3)
            {
                yield return new[]
                {
                    face.Corners[corners[first]].Place, face.Corners[corners[first + 1]].Place,
                    face.Corners[corners[first + 2]].Place,
                };
            }
        }
    }
}

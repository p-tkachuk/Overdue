using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>A map that has been read. Nothing in it changes.</summary>
    internal sealed class Map : IMap
    {
        private readonly LampPatterns lamps;
        private readonly LitFaces litFaces;
        private readonly FloorLight floorLight;

        /// <param name="faces">The faces that are drawn.</param>
        /// <param name="lights">The samples of each face of the file.</param>
        /// <exception cref="System.IO.InvalidDataException">The map's tree is none.</exception>
        public Map(
            string name, MapFile file, IReadOnlyList<Face> faces, IReadOnlyList<FaceLight> lights, LampPatterns lamps)
        {
            this.lamps = lamps;
            Name = name;
            Things = file.Things;
            ThingsText = file.ThingsText;
            Bodies = file.Bodies.Select(body => new Body(body.Lowest, body.Highest)).ToArray();
            Faces = faces;
            litFaces = new LitFaces(file, faces, lights);
            floorLight = new FloorLight(file, lights, lamps);
        }

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

        public string ThingsText { get; }

        public IReadOnlyList<Body> Bodies { get; }

        public IReadOnlyList<Face> Faces { get; }

        public ILightmaps Light() => new Lightmaps(litFaces, lamps);

        public Vector3 LightAt(Vector3 place, Lights lights) => floorLight.At(place, lights);
    }
}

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
        private readonly MapSpace space;

        /// <param name="faces">The faces that are drawn.</param>
        /// <param name="lights">The samples of each face of the file.</param>
        /// <exception cref="System.IO.InvalidDataException">
        /// The map's tree is none, or what it says about sight is damaged.
        /// </exception>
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
            var tree = new SpaceTree(file);
            floorLight = new FloorLight(file, tree, lights, lamps);
            space = new MapSpace(file, tree);
            Fogs = FogReader.Read(file);
        }

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

        public string ThingsText { get; }

        public IReadOnlyList<Body> Bodies { get; }

        public IReadOnlyList<Face> Faces { get; }

        public IReadOnlyList<FogBody> Fogs { get; }

        public ILightmaps Light() => new Lightmaps(litFaces, lamps);

        public ISight Sight() => new MapSight(space);

        public Vector3 LightAt(Vector3 place, Lights lights) => floorLight.At(place, lights);
    }
}

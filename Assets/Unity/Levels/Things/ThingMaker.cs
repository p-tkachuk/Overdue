using System;
using Overdue.Levels;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Makes what draws the things of a level. It owns what they share: their models, materials and numbers, but not
    /// their pictures.
    /// </summary>
    internal sealed class ThingMaker : IDisposable
    {
        private readonly ThingNumbers numbers = new ThingNumbers();
        private readonly ModelMaterials materials;
        private readonly LevelLight light;
        private readonly Transform parent;

        // Null until there is a square.
        private SquareForm square;

        /// <param name="parent">Where Unity has the level.</param>
        public ThingMaker(Level level, ModelSource source, PictureShelf pictures, Shader shader, Transform parent)
        {
            this.parent = parent;
            materials = new ModelMaterials(shader);
            Passes = new PassShelf(pictures, materials);
            Models = new ModelShelf(source, Passes);
            light = new LevelLight(level, source.Lights);
        }

        public ModelShelf Models { get; }

        public PassShelf Passes { get; }

        public ModelThing Make(Entity thing, LookForm look) => new ModelThing(
            thing, look, new DrawnModel($"Thing {thing.Number}", look, light, numbers, parent));

        /// <summary>For a model that is none of a thing's, and on which no light of the map falls.</summary>
        public DrawnModel MakeAtFullLight(string name, LookForm look) =>
            new DrawnModel(name, look, null, numbers, parent);

        public PointerTrail MakeTrail() => new PointerTrail(numbers, materials, parent);

        public Square MakeSquare(Entity thing)
        {
            square ??= new SquareForm(numbers, materials);
            return new Square(thing, square, numbers, parent);
        }

        /// <summary>Has the graphics card show all things as they are now.</summary>
        public void SendNumbers() => numbers.Send();

        /// <summary>To be asked when nothing is left that it has made.</summary>
        public void Dispose()
        {
            square?.Dispose();
            Models.Dispose();
            materials.Dispose();
            numbers.Dispose();
        }
    }
}

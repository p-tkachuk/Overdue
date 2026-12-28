using System;
using Overdue.Chance;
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
        private readonly Dice dice;
        private readonly Transform parent;

        // Each is null until there is a thing with it.
        private SquareForm square;
        private HypercubeForm hypercube;

        /// <param name="dice">For colours that are made by chance.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public ThingMaker(
            Level level, ModelSource source, PictureShelf pictures, Shader shader, Dice dice, Transform parent)
        {
            this.dice = dice;
            this.parent = parent;
            materials = new ModelMaterials(shader);
            Passes = new PassShelf(pictures, materials);
            Models = new ModelShelf(source, Passes);
            light = new LevelLight(level, source.Lights);
        }

        public ModelShelf Models { get; }

        public PassShelf Passes { get; }

        /// <summary>Whether a model is in a file, for <see cref="Models"/>. One that is null is in none.</summary>
        public static bool IsOfFile(string model) => model != null && !IsMade(model);

        /// <summary>
        /// Whether a model is in no file, and a thing with it is made by <see cref="MakeWithoutFile"/>.
        /// </summary>
        public static bool IsMade(string model) => model == Look.SQUARE || model == Look.HYPERCUBE;

        public ModelThing Make(Entity thing, LookForm look) => new ModelThing(
            thing, look, new DrawnModel($"Thing {thing.Number}", look, light, numbers, parent));

        /// <summary>For a model that is none of a thing's, and on which no light of the map falls.</summary>
        public DrawnModel MakeAtFullLight(string name, LookForm look) =>
            new DrawnModel(name, look, null, numbers, parent);

        public PointerTrail MakeTrail() => new PointerTrail(numbers, materials, parent);

        /// <param name="thing">Has a model that <see cref="IsMade"/>.</param>
        public MadeThing MakeWithoutFile(Entity thing)
        {
            if (thing.Look.Model == Look.SQUARE)
            {
                square ??= new SquareForm(numbers, materials);
                return new Square(thing, square, numbers, parent);
            }

            hypercube ??= new HypercubeForm(materials);
            return new Hypercube(thing, hypercube, dice, numbers, parent);
        }

        /// <summary>Has the graphics card show all things as they are now.</summary>
        public void SendNumbers() => numbers.Send();

        /// <summary>To be asked when nothing is left that it has made.</summary>
        public void Dispose()
        {
            square?.Dispose();
            hypercube?.Dispose();
            Models.Dispose();
            materials.Dispose();
            numbers.Dispose();
        }
    }
}

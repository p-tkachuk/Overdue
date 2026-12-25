using System;
using Overdue.Files;
using Overdue.Models;

namespace Overdue.Unity.Levels
{
    /// <summary>What the view asks about the models of people and things, beside the level itself.</summary>
    public sealed class ModelSource
    {
        /// <param name="holds">
        /// Whether a condition holds now, written as the dialogs write theirs, for <see cref="IModel.Look"/>.
        /// </param>
        /// <param name="pointer">
        /// The model of the floating pointer, written as in a thing's look; null for none.
        /// </param>
        public ModelSource(
            IModels names, IKept<IModel> models, IModelLights lights, Func<string, bool> holds, string pointer = null)
        {
            Pointer = pointer;
            Names = names;
            Models = models;
            Lights = lights;
            Holds = holds;
        }

        /// <summary>Only for <see cref="IModels.Name"/>: what is read comes from <see cref="Models"/>.</summary>
        public IModels Names { get; }

        /// <summary>The models by their files' paths, kept from level to level.</summary>
        public IKept<IModel> Models { get; }

        public IModelLights Lights { get; }

        public Func<string, bool> Holds { get; }

        /// <summary>The model of <see cref="Showing.Shown.Pointer"/>, the same in every level; null for none.</summary>
        public string Pointer { get; }
    }
}

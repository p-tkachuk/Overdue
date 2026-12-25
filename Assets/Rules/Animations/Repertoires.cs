using System.Collections.Generic;
using Overdue.Files;
using Overdue.Models;

namespace Overdue.Animations
{
    /// <summary>What the models of a level can do. All who have the same model share one.</summary>
    internal sealed class Repertoires
    {
        private readonly IKept<IModel> models;
        private readonly IModels names;
        private readonly Dictionary<IModel, Repertoire> known = new Dictionary<IModel, Repertoire>();

        public Repertoires(IKept<IModel> models, IModels names)
        {
            this.models = models;
            this.names = names;
        }

        /// <summary>What a model can do as the game's data writes it; null without one.</summary>
        public Repertoire Of(string model) => Get(PathOf(model));

        /// <summary>The file of a model as the game's data writes it; null for none.</summary>
        public string PathOf(string model) => string.IsNullOrEmpty(model) ? null : names.Name(model).Path;

        /// <summary>What the model of a file can do; null when there is none or it cannot be read.</summary>
        public Repertoire Get(string path)
        {
            IModel model = path == null ? null : models.Get(path);
            if (model == null)
            {
                return null;
            }

            if (!known.TryGetValue(model, out Repertoire repertoire))
            {
                repertoire = new Repertoire(model);
                known.Add(model, repertoire);
            }

            return repertoire;
        }
    }
}

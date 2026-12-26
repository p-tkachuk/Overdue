using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>Finds the spots on people and things that something is fastened to or comes out of.</summary>
    internal sealed class Spots
    {
        private readonly IKept<IModel> models;
        private readonly IModels names;

        // The file of each model that was asked for, by what the level's record has for the model.
        private readonly Dictionary<string, string> paths = new Dictionary<string, string>();

        public Spots(IKept<IModel> models, IModels names)
        {
            this.models = models;
            this.names = names;
        }

        /// <returns>False when he has no model, or it has no spot of this name.</returns>
        public bool TryFind(Entity whose, string name, out SpotOnModel spot)
        {
            spot = default;
            Look look = whose.Look;
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(look.Model) || look.Model == Look.SQUARE)
            {
                return false;
            }

            IModel model = models.Get(PathOf(look.Model));
            if (model == null || !model.TryFindSpot(name, out int number))
            {
                return false;
            }

            spot = new SpotOnModel(model, number, MomentIn(model, look.Moment));
            return true;
        }

        private string PathOf(string written)
        {
            if (!paths.TryGetValue(written, out string path))
            {
                path = names.Name(written).Path;
                paths.Add(written, path);
            }

            return path;
        }

        // One who has just got another model can still show a frame that only the old one has.
        private static Moment MomentIn(IModel model, Moment moment)
        {
            int last = model.FrameCount - 1;
            return moment.Frame <= last && moment.Next <= last ? moment
                : new Moment(Math.Min(moment.Frame, last), Math.Min(moment.Next, last), moment.Share);
        }
    }
}

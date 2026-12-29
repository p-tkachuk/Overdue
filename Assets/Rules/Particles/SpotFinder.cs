using System.Numerics;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Particles
{
    /// <summary>
    /// Finds a spot of an entity's model by its name. The entity may get another model at any time; until then the spot
    /// is not looked for again.
    /// </summary>
    internal sealed class SpotFinder
    {
        private const int LETTERS_THAT_COUNT = 8;

        private readonly IKept<IModel> models;
        private readonly IModels names;
        private readonly Entity entity;
        private readonly string spotName;
        private int modelsGiven = -1;
        private IModel model;
        private int spot;

        /// <param name="spotName">Null for none.</param>
        public SpotFinder(IKept<IModel> models, IModels names, Entity entity, string spotName)
        {
            this.models = models;
            this.names = names;
            this.entity = entity;
            this.spotName = spotName != null && spotName.Length > LETTERS_THAT_COUNT
                ? spotName.Substring(0, LETTERS_THAT_COUNT) : spotName;
        }

        /// <summary>
        /// Where it is when the entity stands like this and is so large, as its model shows itself now.
        /// </summary>
        /// <returns>False when there is no such spot.</returns>
        public bool TryFind(Vector3 place, Vector3 angles, Vector3 scale, out Spot found)
        {
            found = default;
            if (spotName == null)
            {
                return false;
            }

            Look look = entity.Look;
            if (modelsGiven != look.ModelsGiven)
            {
                modelsGiven = look.ModelsGiven;
                model = ModelWithSpot(look.Model);
            }

            if (model == null)
            {
                return false;
            }

            var stance = new Stance(place, angles, scale, look.Offset, look.ScalesWhole);
            Standing standing = model.Stand(stance, look.Moment);
            found = model.SpotAt(spot, look.Moment, standing);
            return true;
        }

        // Null when there is none, or when it does not have the spot.
        private IModel ModelWithSpot(string written)
        {
            if (written == null || written == Look.SQUARE)
            {
                return null;
            }

            IModel read = models.Get(names.Name(written).Path);
            return read != null && read.TryFindSpot(spotName, out spot) ? read : null;
        }
    }
}

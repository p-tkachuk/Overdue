using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>A spot on what somebody shows of his model now.</summary>
    internal readonly struct SpotOnModel
    {
        private readonly IModel model;
        private readonly int number;
        private readonly Moment moment;

        public SpotOnModel(IModel model, int number, Moment moment)
        {
            this.model = model;
            this.number = number;
            this.moment = moment;
        }

        /// <summary>Where it is in the map when he stands like this.</summary>
        public Spot At(in Stance stance) => model.SpotAt(number, moment, model.Stand(stance, moment));
    }
}

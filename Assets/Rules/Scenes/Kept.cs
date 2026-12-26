using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>What somebody had before a script got him, and gets back when it lets go of him.</summary>
    internal readonly struct Kept
    {
        private readonly string model;
        private readonly bool isHidden;
        private readonly Stops stops;
        private readonly string own;

        private Kept(Entity entity)
        {
            model = entity.Look.Model;
            isHidden = entity.Look.IsHidden;
            stops = entity.Stops;
            own = entity.Animation.Own;
        }

        public static Kept Of(Entity entity) => new Kept(entity);

        /// <param name="withModel">False for one who keeps the model that he has now.</param>
        public void GiveBack(Entity entity, bool withModel)
        {
            // One that is given counts as another, also when it is the same.
            if (withModel && entity.Look.Model != model)
            {
                entity.Look.Model = model;
            }

            entity.Look.IsHidden = isHidden;
            entity.Stops = stops;
            entity.Animation.Own = own;
        }
    }
}

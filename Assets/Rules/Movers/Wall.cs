using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A wall that vanishes when it is used, and may come back.</summary>
    internal sealed class Wall : Thing
    {
        // With either of these it changes with every use.
        private const int COMES_BACK = 2 | 4;

        private readonly bool comesBack;

        public Wall(Entity entity)
            : base(entity) => comesBack = Wording.HasFlag(entity, COMES_BACK);

        public override void Use(Entity user)
        {
            bool isStopping = Entity.Stops == Stops.Body;
            if (isStopping || comesBack)
            {
                Entity.Stops = isStopping ? Stops.Nothing : Stops.Body;
                Entity.Look.IsHidden = isStopping;
            }
        }
    }
}

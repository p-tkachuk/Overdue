using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Sparks or smoke, which each use hides or shows again.</summary>
    internal sealed class Sparks : Thing
    {
        public Sparks(Entity entity)
            : base(entity)
        {
        }

        public override void Use(Entity user) => Entity.Look.IsHidden = !Entity.Look.IsHidden;
    }
}

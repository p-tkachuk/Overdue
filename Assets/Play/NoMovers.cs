using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Play
{
    /// <summary>Until the part Movers is there: doors and lifts stand still, whoever touches or uses them.</summary>
    internal sealed class NoMovers : IMoversRun
    {
        public void Tick(Entity entity)
        {
        }

        public void Use(Entity used, Entity user)
        {
        }

        public void UseNamed(string name)
        {
        }

        public void Touch(Entity met, Entity mover)
        {
        }
    }
}

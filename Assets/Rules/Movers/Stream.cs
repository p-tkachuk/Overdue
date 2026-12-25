using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Throws the leader as long as he is in it, such as air that streams.</summary>
    internal sealed class Stream : Thing
    {
        private const string SPEED = "speed";

        // The map writes a tenth of the units in a second.
        private const float UNITS = 10;

        private readonly Surroundings around;
        private readonly Vector3 speed;

        public Stream(Entity entity, Surroundings around)
            : base(entity)
        {
            this.around = around;
            speed = Straight.DirectionOf(entity) * ((float)Wording.NumberOf(entity, SPEED) * UNITS);
        }

        public override void Touch(Entity mover)
        {
            if (around.IsLeader(mover))
            {
                around.Requests.Throw(speed);
            }
        }
    }
}

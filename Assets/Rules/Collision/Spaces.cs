using Overdue.Levels;

namespace Overdue.Collision
{
    /// <summary>Makes the space of each level.</summary>
    public sealed class Spaces : ICollision
    {
        public ISpace Enter(Level level) => new Space(level);
    }
}

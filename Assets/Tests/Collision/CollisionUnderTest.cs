using Overdue.Collision;

namespace Overdue.Tests
{
    internal static class CollisionUnderTest
    {
        public static ICollision Create() => new Spaces();
    }
}

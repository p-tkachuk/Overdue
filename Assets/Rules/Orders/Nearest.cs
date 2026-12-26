using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The nearest of those that are offered: of two who are as near, the first.</summary>
    internal struct Nearest
    {
        private double squared;

        /// <param name="radius">Only those nearer than this count.</param>
        public Nearest(double radius)
        {
            squared = radius > 0.0 ? radius * radius : 0.0;
            Who = null;
        }

        /// <summary>Null while nobody was near enough.</summary>
        public Entity Who { get; private set; }

        /// <param name="distance">The square of how far away it is.</param>
        public void Offer(Entity who, double distance)
        {
            if (distance < squared)
            {
                squared = distance;
                Who = who;
            }
        }
    }
}

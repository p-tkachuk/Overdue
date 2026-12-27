using System;

namespace Overdue.Battles
{
    /// <summary>
    /// The way of the view round the cylinder: the yaw that is wanted, and its own, which goes after it. It stands a
    /// little before it gets there. So from one end of half a circle to the other it goes back as it came, however long
    /// the frames are and whatever is lost by rounding.
    /// </summary>
    internal sealed class ViewCourse
    {
        // How little that is at most, in degrees. Rounding loses much less.
        private const double NEAR_ENOUGH = 1e-9;

        private readonly ViewArc arc = new ViewArc();
        private double wanted;

        /// <summary>Its own yaw, seen from the middle.</summary>
        public double Yaw { get; private set; }

        /// <summary>Lets the wanted yaw be only within a part of the circle, from now on.</summary>
        public void KeepWithin(float yaw, float width)
        {
            arc.Set(yaw, width);
            Want(wanted);
        }

        /// <summary>Wants another yaw, or the end of the part of the circle that is nearer to it.</summary>
        public void Want(double yaw) => wanted = arc.Keep(yaw);

        /// <summary>Is at once where it was to be.</summary>
        public void Arrive() => Yaw = wanted;

        /// <summary>
        /// Goes a share of the shorter way that is left. When both are equally long it goes to lower yaws.
        /// </summary>
        public void Go(double share)
        {
            double way = ViewAngles.Name(wanted - Yaw);
            if (share >= 1.0)
            {
                Arrive();
            }
            else if (Math.Abs(way) > NEAR_ENOUGH)
            {
                Yaw = ViewAngles.Name(Yaw + way * share);
            }
        }
    }
}

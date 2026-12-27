namespace Overdue.Battles
{
    /// <summary>The part of the circle within which a yaw is kept; at first all of it.</summary>
    internal sealed class ViewArc
    {
        // So far outside, in degrees, a yaw is still left as it is.
        private const double LEEWAY = 1.0;

        // From where on, and how much further. The whole circle has no end to which something could be brought.
        private double start;
        private double width = ViewAngles.CIRCLE;

        /// <param name="yaw">Where it begins; below 0 for the whole circle.</param>
        /// <param name="width">How far it goes from there to higher yaws; 0 or less for the whole circle.</param>
        public void Set(float yaw, float width)
        {
            bool isPart = yaw >= 0f && width > 0f;
            start = isPart ? yaw : 0.0;
            this.width = isPart ? width : ViewAngles.CIRCLE;
        }

        /// <summary>The yaw itself, or the nearer end for one that is outside.</summary>
        public double Keep(double yaw)
        {
            double fromStart = ViewAngles.Name(yaw - start);
            fromStart = fromStart < 0.0 ? fromStart + ViewAngles.CIRCLE : fromStart;
            double behindEnd = fromStart - width;
            double beforeStart = ViewAngles.CIRCLE - fromStart;
            if (behindEnd <= LEEWAY || beforeStart <= LEEWAY)
            {
                return yaw;
            }

            return beforeStart <= behindEnd ? start : start + width;
        }
    }
}

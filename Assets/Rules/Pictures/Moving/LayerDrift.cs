using System;

namespace Overdue.Pictures
{
    /// <summary>How far a layer has moved since it was started, in its own widths and heights.</summary>
    internal abstract class LayerDrift
    {
        /// <summary>To the left, from 0 to 1. After a whole width it looks as before.</summary>
        public double Left { get; private set; }

        /// <summary>Upwards, from 0 to 1.</summary>
        public double Up { get; private set; }

        /// <summary>Goes on for this many seconds.</summary>
        public abstract void Move(double seconds);

        protected void Shift(double left, double up)
        {
            Left = WithoutWhole(Left + left);
            Up = WithoutWhole(Up + up);
        }

        private static double WithoutWhole(double value) => value - Math.Floor(value);
    }
}

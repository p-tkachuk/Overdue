namespace Overdue.Pictures
{
    /// <summary>A layer that moves straight on, or stands still.</summary>
    internal sealed class ScrollingDrift : LayerDrift
    {
        private readonly double speedLeft;
        private readonly double speedUp;

        /// <param name="speedLeft">Widths a second to the left; below 0 to the right.</param>
        /// <param name="speedUp">Heights a second upwards; below 0 downwards.</param>
        public ScrollingDrift(double speedLeft, double speedUp)
        {
            this.speedLeft = speedLeft;
            this.speedUp = speedUp;
        }

        public override void Move(double seconds) => Shift(speedLeft * seconds, speedUp * seconds);
    }
}

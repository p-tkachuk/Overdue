using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>Where a layer lies while it is played, in whole pixels.</summary>
    internal sealed class LayerPlace
    {
        private readonly Layer layer;
        private readonly LayerDrift drift;

        public LayerPlace(Layer layer, Dice dice)
        {
            this.layer = layer;
            drift = layer.Start(dice);
        }

        /// <summary>The layer's pixel that is seen at the left edge of the picture.</summary>
        public int Left { get; private set; }

        /// <summary>The layer's pixel that is seen at the top edge of the picture.</summary>
        public int Top { get; private set; }

        /// <returns>Whether it lies elsewhere now.</returns>
        public bool Move(double seconds)
        {
            drift.Move(seconds);

            // Rounding can make a whole width of what is just below it.
            int left = (int)(drift.Left * layer.Width) % layer.Width;
            int top = (int)(drift.Up * layer.Height) % layer.Height;
            bool hasMoved = left != Left || top != Top;
            Left = left;
            Top = top;
            return hasMoved;
        }
    }
}

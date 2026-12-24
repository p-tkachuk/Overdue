namespace Overdue.Pictures
{
    /// <summary>Two layers that are being played.</summary>
    internal sealed class PlayingLayers : MovingPicture
    {
        private readonly Layers layers;
        private readonly LayerPlace mother;
        private readonly LayerPlace father;

        public PlayingLayers(Layers layers, LayerPlace mother, LayerPlace father)
            : base(layers.First)
        {
            this.layers = layers;
            this.mother = mother;
            this.father = father;
        }

        protected override bool Move(double seconds)
        {
            bool hasMoved = mother.Move(seconds) | father.Move(seconds);
            return hasMoved && layers.Lay(Pixels, mother.Left, mother.Top, father.Left, father.Top);
        }
    }
}

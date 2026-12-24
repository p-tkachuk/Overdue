using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>What a screen without a station shows.</summary>
    internal sealed class Noise : IMovement
    {
        private readonly Channels channels;
        private readonly byte[] first;

        /// <param name="first">What is seen before it begins, for there is no chance without dice.</param>
        public Noise(Channels channels, byte[] first, bool isSmooth)
        {
            this.channels = channels;
            this.first = first;
            IsSmooth = isSmooth;
        }

        public bool IsSmooth { get; }

        public bool IsRepeated => true;

        /// <summary>It has nothing beside the picture itself.</summary>
        public long Size => 0;

        public IMovingPicture Start(Dice dice) => new PlayingNoise(channels, first, dice);
    }
}

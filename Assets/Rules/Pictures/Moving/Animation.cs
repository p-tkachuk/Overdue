using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>Pictures that are laid over each other in turn.</summary>
    internal sealed class Animation : IMovement
    {
        private readonly AnimationFrame[] frames;
        private readonly int width;

        /// <param name="frames">No frames that are joined lead round in a circle.</param>
        /// <param name="ground">What the first frame is laid onto.</param>
        /// <param name="bitmapsSize">How many bytes the frames' pictures take up.</param>
        public Animation(
            AnimationFrame[] frames, int width, byte[] ground, long bitmapsSize, bool isSmooth, bool isRepeated)
        {
            this.frames = frames;
            this.width = width;
            Size = bitmapsSize;
            IsSmooth = isSmooth;
            IsRepeated = isRepeated;
            First = (byte[])ground.Clone();
            LayOn(0, First, out _);
        }

        /// <summary>The pixels as they are when it starts, with the first frame laid on.</summary>
        public byte[] First { get; }

        public bool IsSmooth { get; }

        public bool IsRepeated { get; }

        public long Size { get; }

        public IMovingPicture Start(Dice dice) => new PlayingAnimation(this);

        /// <summary>Whether there is a frame with this number.</summary>
        public bool HasFrame(int number) => number >= 0 && number < frames.Length;

        /// <summary>Lays a frame onto the pixels, and those that are joined to it.</summary>
        /// <returns>The last of them, which is seen from now on.</returns>
        public AnimationFrame LayOn(int number, byte[] pixels, out bool hasChanged)
        {
            AnimationFrame frame = frames[number];
            hasChanged = frame.LayOn(pixels, width);
            while (frame.IsJoinedToNext)
            {
                frame = frames[frame.Next];
                hasChanged |= frame.LayOn(pixels, width);
            }

            return frame;
        }
    }
}

namespace Overdue.Pictures
{
    /// <summary>An animation that is being played.</summary>
    internal sealed class PlayingAnimation : MovingPicture
    {
        private readonly Animation animation;

        private AnimationFrame frame;
        private double secondsLeft;

        public PlayingAnimation(Animation animation)
            : base(animation.First)
        {
            this.animation = animation;
            GoTo(0);
        }

        public override bool GoTo(int number)
        {
            if (!animation.HasFrame(number))
            {
                return false;
            }

            secondsLeft = 0;
            return LayOn(number);
        }

        protected override bool Move(double seconds)
        {
            bool hasChanged = false;
            secondsLeft -= seconds;
            while (secondsLeft <= 0 && !frame.IsLast)
            {
                hasChanged |= LayOn(frame.Next);
            }

            return hasChanged;
        }

        // The time that the frame before was seen for too long is taken from this one's.
        private bool LayOn(int number)
        {
            frame = animation.LayOn(number, Pixels, out bool hasChanged);
            secondsLeft += frame.Seconds;
            return hasChanged;
        }
    }
}

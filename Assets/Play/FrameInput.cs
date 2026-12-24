namespace Overdue.Play
{
    /// <summary>What App gathers for one frame.</summary>
    public readonly struct FrameInput
    {
        /// <param name="seconds">The seconds that really passed since the frame before.</param>
        public FrameInput(float seconds)
        {
            Seconds = seconds;
        }

        public float Seconds { get; }
    }
}

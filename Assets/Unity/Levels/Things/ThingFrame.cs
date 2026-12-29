using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Unity.Levels
{
    /// <summary>What the things have to know of the frame that is shown.</summary>
    internal readonly struct ThingFrame
    {
        /// <param name="number">Goes up from frame to frame, from 1 on.</param>
        /// <param name="seconds">The time in the level.</param>
        /// <param name="passed">How many seconds have gone by since the last frame.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public ThingFrame(
            long number, Shown shown, double seconds, float passed, float share, ThingSight sight, LevelCamera camera)
        {
            Number = number;
            Shown = shown;
            Seconds = seconds;
            Passed = passed;
            Share = share;
            Sight = sight;
            Camera = camera;
        }

        public long Number { get; }

        public Shown Shown { get; }

        public double Seconds { get; }

        public float Passed { get; }

        public float Share { get; }

        public ThingSight Sight { get; }

        public LevelCamera Camera { get; }

        /// <summary>
        /// Whether a thing goes by all that is drawn of it when its box is out of sight. The scenes were made for the
        /// usual picture, and put pieces of a city where only their boxes are out of sight. In a wider window there would
        /// be a hole beside that picture.
        /// </summary>
        public bool GoesByDrawn(Entity thing) => thing.Driver == Driver.Scene && Camera.IsWide;
    }
}

using System;
using Overdue.Leading;
using Overdue.Timing;

namespace Overdue.Skills
{
    /// <summary>Has the camera look nearer and farther, by the angle of view.</summary>
    internal sealed class Zoom
    {
        // In degrees, and in degrees for each second of the game's time.
        private const float NARROWEST = 20f;
        private const float WIDEST = 90f;
        private const float SPEED = 30f;

        // What the view has while nobody looks through the camera.
        private const float USUAL = 90f;

        private readonly ILens lens;
        private readonly Clock clock;

        // -1 while the angle gets smaller, 1 while it gets larger, else 0.
        private int direction;

        public Zoom(ILens lens, Clock clock)
        {
            this.lens = lens;
            this.clock = clock;
        }

        public void BeginIn() => direction = -1;

        public void BeginOut() => direction = 1;

        /// <summary>Ends either of them.</summary>
        public void End() => direction = 0;

        /// <summary>One frame in which the camera is out. The angle stays while the game stands still.</summary>
        public void Frame()
        {
            if (direction != 0 && clock.Seconds > 0f)
            {
                lens.Set(Math.Clamp(lens.Angle + direction * SPEED * clock.Seconds, NARROWEST, WIDEST));
            }
        }

        /// <summary>
        /// The camera is put away: sets the angle that the view has without it. What was begun and not ended goes on
        /// when the camera is out again, as its key is still held then.
        /// </summary>
        public void GiveBack() => lens.Set(USUAL);
    }
}

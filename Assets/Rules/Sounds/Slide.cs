using System;

namespace Overdue.Sounds
{
    /// <summary>A number that goes evenly from one to another within some seconds, and then stays.</summary>
    internal struct Slide
    {
        private readonly float from;
        private readonly float to;
        private readonly float seconds;
        private float passed;

        /// <param name="seconds">0 or less to be there at once.</param>
        public Slide(float from, float to, float seconds)
        {
            this.from = from;
            this.to = to;
            this.seconds = seconds;
            passed = 0f;
        }

        public bool IsThere => !(passed < seconds);

        public float Value => IsThere ? to : from + (to - from) * (passed / seconds);

        public void GoOn(float time) => passed = IsThere ? passed : Math.Min(passed + time, seconds);

        public static Slide At(float value) => new Slide(value, value, 0f);
    }
}

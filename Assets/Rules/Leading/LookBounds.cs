namespace Overdue.Leading
{
    /// <summary>How far he can look round, up and down out of his own eyes.</summary>
    internal sealed class LookBounds
    {
        // Every yaw, and pitches from nearly straight up to nearly straight down.
        private static readonly Arc ANY_YAW = new Arc(0f, 0f);
        private static readonly Arc FIRST_PITCHES = new Arc(-89f, 178f);

        public Arc Yaws { get; set; } = ANY_YAW;

        public Arc Pitches { get; set; } = FIRST_PITCHES;

        /// <summary>As it is each time that he begins to look out of his own eyes.</summary>
        public void Reset()
        {
            Yaws = ANY_YAW;
            Pitches = FIRST_PITCHES;
        }

        /// <summary>The look itself, or for one that is beyond an arc the one at its end.</summary>
        public Gaze Keep(Gaze look) => new Gaze(Pitches.KeepPitch(look.Pitch), Yaws.Keep(look.Yaw));
    }
}

using System;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>Where the leader is seen from while the player walks him.</summary>
    public sealed class LeaderView : ILeaderView
    {
        private const string LENS_LINE = "fov";
        private const string SMOOTH = "sinusoidal";
        private const float MILLISECOND = 0.001f;

        private const string YAW_LINE = "firstperson_yawbounds";
        private const string PITCH_LINE = "firstperson_pitchbounds";

        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Views views;
        private readonly Pointer pointer;
        private readonly ISettings settings;
        private readonly ViewVariables variables;
        private readonly Lens lens = new Lens();

        // The view of the level entered last; null before the first.
        private LeaderViewRun run;

        /// <param name="console">
        /// The commands of the console, which get those for the angle of view and for how far he can look out of his
        /// own eyes.
        /// </param>
        public LeaderView(
            Clock clock, Holds holds, Views views, Pointer pointer, ISettings settings, ICommands console)
        {
            this.clock = clock;
            this.holds = holds;
            this.views = views;
            this.pointer = pointer;
            this.settings = settings;
            variables = new ViewVariables(settings);
            console.Add(LENS_LINE, SetLens);
            console.Add(YAW_LINE, call => SetArc(call, arc => run?.KeepYaw(arc)));
            console.Add(PITCH_LINE, call => SetArc(call, arc => run?.KeepPitch(arc)));
        }

        public ILens Lens => lens;

        public ILeaderViewRun Enter(Level level)
        {
            lens.Reset();
            run = new LeaderViewRun(level, clock, holds, views, pointer, variables, new ViewSettings(settings), lens);
            return run;
        }

        private void SetLens(ICall call)
        {
            if (call.Count > 0)
            {
                float seconds = call.Count > 1 ? (float)call.Number(1) * MILLISECOND : 0f;
                bool isSmooth = call.Count > 2
                    && string.Equals(call.Text(2), SMOOTH, StringComparison.OrdinalIgnoreCase);
                lens.Set((float)call.Number(0), seconds, isSmooth);
            }
        }

        // A line with fewer numbers does nothing.
        private static void SetArc(ICall call, Action<Arc> set)
        {
            if (call.Count >= 2)
            {
                set(new Arc((float)call.Number(0), (float)call.Number(1)));
            }
        }
    }
}

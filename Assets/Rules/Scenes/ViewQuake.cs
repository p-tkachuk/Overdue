using System;
using System.Numerics;
using Overdue.Chance;
using Overdue.Cutscenes;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>The shaking of the view, and of the water with it. A level has one.</summary>
    internal sealed class ViewQuake
    {
        private readonly IQuake quake;
        private readonly Clock clock;
        private readonly Func<float> chance;

        public ViewQuake(ICutscenes cutscenes, Clock clock, Dice dice)
        {
            quake = cutscenes.Quake();
            this.clock = clock;
            chance = dice.Share;
        }

        /// <param name="turn">The most each angle is off.</param>
        /// <param name="along">The most the place is off along the camera's forward, right and up.</param>
        public void Start(Vector3 turn, Vector3 along, Vector3 cameraAngles) => quake.Start(turn, along, cameraAngles);

        /// <summary>The view is still at once, and the water goes on.</summary>
        public void Stop() => quake.Stop();

        public void Show(Shown shown)
        {
            // While the time stands still the view stays as far off as it is.
            if (clock.Seconds > 0f)
            {
                quake.Step(clock.Seconds, chance);
            }

            Eye eye = shown.Eye;
            shown.Eye = new Eye(eye.Place + quake.Shift, eye.Angles + quake.Turn, eye.FieldOfView, eye.IsInSpace);
            shown.WaterSwell = quake.Swell;
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Screens
{
    /// <summary>The sign of a new goal, which comes up at the lower right and goes again.</summary>
    internal sealed class GoalSign
    {
        private const string PICTURE = "graphics/fatgoalicon.tga";

        // How long it takes to come and to go, and how long it stays between, in seconds.
        private const double COMES = 25.0 / 60.0, STAYS = 2.0 / 60.0, GOES = 100.0 / 60.0;

        private static readonly Vector2 PLACE = new Vector2(608f, 416f);

        private readonly IPainter painter;
        private readonly IMachine machine;

        private bool isRaised;
        private bool wasHeard;
        private bool isWaiting;

        // How long it has been seen.
        private double seconds;

        public GoalSign(IPainter painter, IMachine machine)
        {
            this.painter = painter;
            this.machine = machine;
        }

        private float Alpha => (float)(
            seconds < COMES ? seconds / COMES
            : seconds <= COMES + STAYS ? 1.0
            : 1.0 - (seconds - COMES - STAYS) / GOES);

        /// <summary>Takes it away.</summary>
        public void Drop() => isRaised = false;

        /// <summary>There is a new goal. Nothing happens while the sign of another one is not over yet.</summary>
        public void Raise()
        {
            if (!isRaised)
            {
                isRaised = true;
                wasHeard = false;
                seconds = 0.0;
            }
        }

        /// <summary>One frame.</summary>
        /// <param name="passed">How long it was, in seconds.</param>
        /// <param name="hasToWait">
        /// Whether it cannot be seen now. It goes on afterwards from where it was, or comes then.
        /// </param>
        public void Frame(double passed, bool hasToWait)
        {
            isWaiting = hasToWait;
            if (!isRaised || isWaiting)
            {
                return;
            }

            if (!wasHeard)
            {
                wasHeard = true;
                ScreenSounds.Play(machine, ScreenSounds.ALERT);
            }

            seconds += passed;
            isRaised = seconds < COMES + STAYS + GOES;
        }

        public void Paint(List<Cutout> to)
        {
            if (isRaised && !isWaiting)
            {
                int first = to.Count;
                painter.Picture(to, PICTURE, PLACE, null, new Vector4(Vector3.One, Alpha));
                Cutout.Send(to, first, WindowSides.Right);
            }
        }
    }
}

using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The black bars that dialogs let grow over the level from above and below, until they meet or are gone. In a
    /// story nothing but a dialog takes them away again: they are there in the next level too.
    /// </summary>
    internal sealed class Letterbox
    {
        // Lower ones are not seen.
        private const float LOWEST = 0.01f;

        private readonly Clock clock;
        private float from;
        private float to;
        private double begun;
        private double length;

        public Letterbox(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>The bars go from one height to another, and stay there.</summary>
        /// <param name="from">On a screen that is 480 high.</param>
        /// <param name="seconds">With 0 they are there at once.</param>
        public void Go(float from, float to, double seconds)
        {
            this.from = from;
            this.to = to;
            length = seconds;
            begun = clock.Now;
        }

        /// <summary>There are none, as when another story begins.</summary>
        public void Clear() => Go(0f, 0f, 0);

        public void Show(Shown shown)
        {
            double passed = clock.Now - begun;
            float height = passed < length ? from + (to - from) * (float)(passed / length) : to;
            shown.BarHeight = height > LOWEST ? height : 0f;
        }
    }
}

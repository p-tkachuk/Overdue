using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>Somebody glows for a while, and may throw a light on what is around him.</summary>
    internal sealed class GlowFade : Fade
    {
        // With less than this there is no light.
        private const float LEAST_REACH = 1f;

        private readonly float from;
        private readonly float to;
        private readonly Glow lightFrom;
        private readonly Glow lightTo;
        private readonly ThrownLight light;
        private readonly Clock clock;

        /// <param name="from">How strongly he glows at first.</param>
        /// <param name="lightFrom">The light at first. Its place does not count.</param>
        /// <param name="light">Of nobody else.</param>
        public GlowFade(
            Entity whose, float from, float to, in Glow lightFrom, in Glow lightTo, ThrownLight light, Clock clock)
            : base(whose)
        {
            this.from = from;
            this.to = to;
            this.lightFrom = lightFrom;
            this.lightTo = lightTo;
            this.light = light;
            this.clock = clock;
        }

        public override void Show(float share)
        {
            Whose.Look.Glow = Between.Numbers(from, to, share);
            float reach = Between.Numbers(lightFrom.Reach, lightTo.Reach, share);
            if (reach >= LEAST_REACH)
            {
                Vector3 color = Between.Places(lightFrom.Color, lightTo.Color, share);
                light.Throw(new Glow(Drawn.PlaceOf(Whose, clock.Share), reach, color));
            }
            else
            {
                light.End();
            }
        }

        public override void End()
        {
            Whose.Look.Glow = 0f;
            light.End();
        }

        public override void Drop() => End();
    }
}

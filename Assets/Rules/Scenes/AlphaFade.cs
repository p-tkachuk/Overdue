using System;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>
    /// How much is seen of somebody goes over. It says each time how he goes with what is behind him, too: a scene that
    /// begins meanwhile makes him whole only until the next frame.
    /// </summary>
    internal sealed class AlphaFade : Fade
    {
        private readonly float from;
        private readonly float to;
        private readonly Blend blend;

        public AlphaFade(Entity whose, float from, float to, Blend blend)
            : base(whose)
        {
            this.from = from;
            this.to = to;
            this.blend = blend;
        }

        public override void Show(float share)
        {
            Whose.Look.Alpha = Math.Clamp(Between.Numbers(from, to, share), 0f, 1f);
            Whose.Look.Blend = blend;
        }
    }
}

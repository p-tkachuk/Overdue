using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>The colour by which somebody is lit goes over.</summary>
    internal sealed class ColorFade : Fade
    {
        private readonly Vector3 from;
        private readonly Vector3 to;

        public ColorFade(Entity whose, Vector3 from, Vector3 to)
            : base(whose)
        {
            this.from = from;
            this.to = to;
        }

        public override void Show(float share) => Set(Whose, Between.Places(from, to, share));

        /// <summary>Gives somebody another colour. How else they are lit stays.</summary>
        public static void Set(Entity whose, Vector3 color)
        {
            Lighting lighting = whose.Look.Lighting;
            whose.Look.Lighting = new Lighting(lighting.Number, color, lighting.Lamp);
        }
    }
}

using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// Something about how somebody is seen that goes over evenly from one value to another. <see cref="Fades"/> has it
    /// go on.
    /// </summary>
    internal abstract class Fade
    {
        protected Fade(Entity whose)
        {
            Whose = whose;
        }

        public Entity Whose { get; }

        /// <summary>The tick of the level in which it began.</summary>
        public long Begun { get; set; }

        /// <summary>In how many ticks it is over.</summary>
        public double Length { get; set; }

        public double ShareAt(double tick) => (tick - Begun) / Length;

        /// <param name="share">How far it is, from 0 to 1.</param>
        public abstract void Show(float share);

        /// <summary>It is over.</summary>
        public virtual void End() => Show(1f);

        /// <summary>It is broken off, wherever it is.</summary>
        public virtual void Drop()
        {
        }
    }
}

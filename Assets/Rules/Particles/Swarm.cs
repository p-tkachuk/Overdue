using System;

namespace Overdue.Particles
{
    /// <summary>All that flies of a generator, in the order in which it began, and its time in milliseconds.</summary>
    internal sealed class Swarm
    {
        /// <summary>How many there can be.</summary>
        public const int MOST = 8192;

        private const int FEW = 16;

        // How long each lives.
        private readonly int life;
        private Particle[] particles = Array.Empty<Particle>();
        private long now;

        // When the first of them is over.
        private long firstEnd = long.MaxValue;

        /// <param name="life">How many milliseconds each lives, by its own haste.</param>
        public Swarm(int life)
        {
            this.life = life;
        }

        public int Count { get; private set; }

        /// <summary>The first of those that have begun in this frame; the count when there is none.</summary>
        public int FirstNew { get; private set; }

        public bool IsFull => Count == MOST;

        public ref Particle this[int index] => ref particles[index];

        /// <summary>How old one is, in milliseconds.</summary>
        public int AgeOf(in Particle particle) => (int)(now - particle.Born);

        /// <summary>Lets time pass. What has come to the end of its life is gone.</summary>
        public void Pass(long milliseconds)
        {
            now += milliseconds;
            if (now >= firstEnd)
            {
                LetGo();
            }

            FirstNew = Count;
        }

        /// <summary>
        /// Takes in one that has begun some milliseconds ago, but not one whose life is over by now. There has to be
        /// room.
        /// </summary>
        public void Add(in Particle particle, int age)
        {
            Particle added = particle;
            added.Born = now - age;
            added.End = particle.Haste > 0f
                ? added.Born + (long)Math.Ceiling(life / (double)particle.Haste) : long.MaxValue;
            if (added.End <= now)
            {
                return;
            }

            firstEnd = Math.Min(firstEnd, added.End);
            if (Count == particles.Length)
            {
                Array.Resize(ref particles, Math.Max(FEW, 2 * Count));
            }

            particles[Count] = added;
            Count++;
        }

        // Those that are over.
        private void LetGo()
        {
            firstEnd = long.MaxValue;
            int kept = 0;
            for (int index = 0; index < Count; index++)
            {
                long end = particles[index].End;
                if (end <= now)
                {
                    continue;
                }

                firstEnd = Math.Min(firstEnd, end);
                if (kept != index)
                {
                    particles[kept] = particles[index];
                }

                kept++;
            }

            Count = kept;
        }
    }
}

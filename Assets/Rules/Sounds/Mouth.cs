using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>Somebody's mouth that goes through the moments of a file of lips.</summary>
    internal sealed class Mouth
    {
        // How fast it opens and shuts, in whole openings a second.
        private const float RATE = 14f;

        private readonly IFaces faces;
        private readonly Entity whose;
        private readonly Lips lips;
        private int next;

        // A bit for each channel that it has opened.
        private int opened;

        public Mouth(IFaces faces, Entity whose, Lips lips)
        {
            this.faces = faces;
            this.whose = whose;
            this.lips = lips;
        }

        /// <summary>Whether it has come to its end, and does nothing any more.</summary>
        public bool IsDone { get; private set; }

        /// <summary>Does what has come since the last time.</summary>
        /// <param name="seconds">Since the voice began.</param>
        public void GoTo(double seconds)
        {
            if (IsDone)
            {
                return;
            }

            for (; next < lips.Moments.Count && lips.Moments[next].Seconds <= seconds; next++)
            {
                int channel = lips.Moments[next].Channel;
                faces.Open(whose, channel, RATE);
                faces.ShutOthers(whose, channel, RATE);
                opened |= 1 << channel;
            }

            if (seconds >= lips.Seconds)
            {
                Shut();
            }
        }

        /// <summary>Shuts at once what it has opened, and is done.</summary>
        public void Shut()
        {
            for (int channel = 0; opened != 0; channel++, opened >>= 1)
            {
                if ((opened & 1) != 0)
                {
                    faces.Clear(whose, channel);
                }
            }

            IsDone = true;
        }
    }
}

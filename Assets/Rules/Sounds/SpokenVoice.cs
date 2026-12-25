using System.Collections.Generic;

namespace Overdue.Sounds
{
    /// <summary>A voice that somebody has asked for, from its beginning until it and its mouths are done.</summary>
    internal sealed class SpokenVoice
    {
        private readonly List<Mouth> mouths;

        // Since it began. A sound is at its beginning in the first frame that it is heard in, and so are the mouths.
        private double seconds;
        private bool hasBegun;

        /// <param name="sound">The number of what is heard; 0 for nothing.</param>
        public SpokenVoice(int number, int sound, List<Mouth> mouths)
        {
            Number = number;
            Sound = sound;
            this.mouths = mouths;
        }

        public int Number { get; }

        public int Sound { get; }

        public bool AreMouthsDone
        {
            get
            {
                foreach (Mouth mouth in mouths)
                {
                    if (!mouth.IsDone)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>A frame that lasts so long.</summary>
        public void Pass(float frame)
        {
            seconds += hasBegun ? frame : 0f;
            hasBegun = true;
            foreach (Mouth mouth in mouths)
            {
                mouth.GoTo(seconds);
            }
        }

        public void ShutMouths()
        {
            foreach (Mouth mouth in mouths)
            {
                mouth.Shut();
            }
        }
    }
}

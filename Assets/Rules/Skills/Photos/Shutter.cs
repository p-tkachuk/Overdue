using System;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Skills
{
    /// <summary>
    /// Has a picture taken of the level. That goes on for some frames, in which nothing may be seen of the camera.
    /// </summary>
    internal sealed class Shutter
    {
        // The frames of one picture. It is taken in the last of them, as that one shows the level.
        private const int FRAMES = 3;

        // The sides of the picture.
        private const int SIZE = 256;

        private readonly IMachine machine;
        private readonly Action<Picture> taken;

        // How many of the frames have been.
        private int frames;

        // Counts what was begun and what was ended, so that a picture is known that comes for something else.
        private int attempt;

        /// <param name="taken">Gets the picture, or null when there is none.</param>
        public Shutter(IMachine machine, Action<Picture> taken)
        {
            this.machine = machine;
            this.taken = taken;
        }

        /// <summary>Whether this frame is one of those in which the camera is not seen.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Begins with a picture. One that was begun before is not taken.</summary>
        public void Open()
        {
            attempt++;
            frames = 0;
            IsOpen = true;
        }

        /// <summary>Ends it. A picture that is still to come does not count.</summary>
        public void Close()
        {
            attempt++;
            IsOpen = false;
        }

        /// <summary>One frame, before it is shown.</summary>
        public void Frame()
        {
            if (!IsOpen)
            {
                return;
            }

            if (frames == FRAMES)
            {
                IsOpen = false;
                return;
            }

            frames++;
            if (frames == FRAMES)
            {
                int asked = attempt;
                machine.Photograph(SIZE, SIZE, picture =>
                {
                    if (asked == attempt)
                    {
                        taken(picture);
                    }
                });
            }
        }
    }
}

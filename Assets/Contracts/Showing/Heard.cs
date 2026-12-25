using System.Collections.Generic;
using System.Numerics;
using Overdue.Sounds;

namespace Overdue.Showing
{
    /// <summary>
    /// What is heard in a frame. Held by Play, filled anew by the part Sounds, and read by Unity's side, which plays it
    /// and decides nothing: how loud each sound is stands here.
    /// </summary>
    public sealed class Heard
    {
        /// <summary>Where it is heard from, in map space.</summary>
        public Eye Ear { get; set; }

        /// <summary>
        /// The sounds that have begun and not ended, each the same object from frame to frame. One that is no more here
        /// is over: it is silent at once, unless it has come to its end by itself.
        /// </summary>
        public List<HeardSound> Sounds { get; } = new List<HeardSound>();

        /// <summary>
        /// Packed sounds that will be wanted soon, and that only Unity can unpack. Each is here for one frame.
        /// </summary>
        public List<Sound> Soon { get; } = new List<Sound>();
    }

    /// <summary>One sound that is heard, as it is in this frame. Made and written by the part Sounds.</summary>
    public sealed class HeardSound
    {
        public HeardSound(Sound sound, bool isLooped)
        {
            Sound = sound;
            IsLooped = isLooped;
        }

        public Sound Sound { get; }

        public bool IsLooped { get; }

        /// <summary>Where it comes from, in map space; null for everywhere.</summary>
        public Vector3? Place { get; set; }

        /// <summary>
        /// How loud it is for the one who hears it, from 0 to 1, with all that makes it softer: the distance, the walls,
        /// the player's volumes.
        /// </summary>
        public float Loudness { get; set; }

        /// <summary>How fast it runs, and so how high it is: 1 as it was recorded, and 0 while it stands still.</summary>
        public float Rate { get; set; } = 1f;

        /// <summary>
        /// How far on it is, in seconds of its file. Unity's side begins there when it could not begin at once.
        /// </summary>
        public float At { get; set; }
    }
}

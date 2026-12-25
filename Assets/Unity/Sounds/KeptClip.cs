using System;
using Overdue.Sounds;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>Unity's clip of one <see cref="Sound"/>, made when it is wanted and kept for the next time.</summary>
    internal abstract class KeptClip : IDisposable
    {
        private readonly Action<string> log;

        protected KeptClip(Sound sound, Action<string> log)
        {
            Sound = sound;
            this.log = log;
        }

        public Sound Sound { get; }

        /// <summary>Null as long as there is none, and for one that cannot be played.</summary>
        public AudioClip Clip { get; private set; }

        /// <summary>About how many bytes the clip takes up; 0 without one.</summary>
        public long Size { get; private set; }

        /// <summary>The number of the last frame that wanted it.</summary>
        public long LastWanted { get; set; }

        /// <summary>
        /// Whether it could not be played. It is not tried again before Unity has begun its sound anew: without
        /// speakers Unity can play nothing, whatever is in the sound.
        /// </summary>
        public bool IsBroken { get; private set; }

        /// <summary>
        /// Unity has begun its sound anew: gives up the clip, as nothing is in it any more. Another is made when it is
        /// wanted again, also of one that could not be played before.
        /// </summary>
        /// <returns>The clip, which somebody has to let go of; null when there was none.</returns>
        public virtual AudioClip Empty()
        {
            AudioClip empty = Clip;
            Clip = null;
            Size = 0;
            IsBroken = false;
            return empty;
        }

        public virtual void Dispose() => Hidden.LetGo(Clip);

        protected void Keep(AudioClip clip, long size)
        {
            Clip = Hidden.Hide(clip);
            Size = size;
        }

        protected void Break(string reason)
        {
            IsBroken = true;
            log?.Invoke($"{Sound.Name} cannot be played: {reason}");
        }
    }
}

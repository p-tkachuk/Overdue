using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Sounds;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>
    /// All of Unity's clips. They are kept also when nobody hears them, as making one takes time, and so does letting
    /// go of one.
    /// </summary>
    internal sealed class Clips : IDisposable
    {
        // In bytes, for all of them together.
        private const long MOST_KEPT = 128_000_000;

        private readonly string unpacked;
        private readonly Action<string> log;
        private readonly Dictionary<Sound, KeptClip> kept = new Dictionary<Sound, KeptClip>();
        private readonly List<PackedClip> underway = new List<PackedClip>();
        private readonly List<AudioClip> empty = new List<AudioClip>();
        private long frame;

        /// <param name="unpacked">The folder for files that Unity has to read.</param>
        /// <param name="log">Takes a line about each sound that cannot be played.</param>
        public Clips(string unpacked, Action<string> log)
        {
            this.unpacked = unpacked;
            this.log = log;
        }

        /// <summary>Goes on with what is being unpacked. Called at the beginning of each frame.</summary>
        public void BeginFrame()
        {
            frame++;
            for (int index = underway.Count - 1; index >= 0; index--)
            {
                underway[index].MoveOn();
                if (!underway[index].IsUnderway)
                {
                    underway.RemoveAt(index);
                }
            }
        }

        /// <summary>
        /// Says that a sound is in this frame's list, or will be soon: what is kept of it stays, and one that is packed
        /// is made ready.
        /// </summary>
        public void Want(Sound sound)
        {
            KeptClip one = Find(sound);
            one.LastWanted = frame;
            if (one is PackedClip packed && !packed.IsUnderway)
            {
                packed.Begin();
                if (packed.IsUnderway)
                {
                    underway.Add(packed);
                }
            }
        }

        /// <summary>The clip of a sound; null when it is not ready yet, or cannot be played.</summary>
        public AudioClip Get(Sound sound)
        {
            KeptClip one = Find(sound);
            (one as WaveClip)?.Make();
            return one.Clip;
        }

        /// <summary>
        /// Unity has begun its sound anew, and nothing is left in the clips. They are made again when wanted, and so is
        /// what could not be played.
        /// </summary>
        public void BeginAnew()
        {
            foreach (KeptClip one in kept.Values)
            {
                AudioClip gone = one.Empty();
                if (gone != null)
                {
                    empty.Add(gone);
                }
            }
        }

        /// <summary>
        /// Lets go of those that the last frame did not want, the longest unwanted first, until few enough are left.
        /// </summary>
        public void Drop()
        {
            LetGoOfEmpty();
            long size = kept.Values.Sum(one => one.Size);
            foreach (KeptClip one in kept.Values.Where(MayGo).OrderBy(one => one.LastWanted).ToList())
            {
                // One without a clip takes no room, and would only be in the way.
                if (one.Clip == null || size > MOST_KEPT)
                {
                    size -= one.Size;
                    kept.Remove(one.Sound);
                    one.Dispose();
                }
            }
        }

        public void Dispose()
        {
            LetGoOfEmpty();
            foreach (KeptClip one in kept.Values)
            {
                one.Dispose();
            }

            kept.Clear();
            underway.Clear();
        }

        // What is broken stays, so that it is not tried again in vain.
        private bool MayGo(KeptClip one) =>
            one.LastWanted < frame && !one.IsBroken && !(one is PackedClip packed && packed.IsUnderway);

        private void LetGoOfEmpty()
        {
            foreach (AudioClip clip in empty)
            {
                Hidden.LetGo(clip);
            }

            empty.Clear();
        }

        private KeptClip Find(Sound sound)
        {
            if (!kept.TryGetValue(sound, out KeptClip one))
            {
                one = sound.Samples == null
                    ? (KeptClip)new PackedClip(sound, unpacked, log)
                    : new WaveClip(sound, log);
                kept.Add(sound, one);
            }

            return one;
        }
    }
}

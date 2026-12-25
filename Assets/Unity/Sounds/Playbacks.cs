using System.Collections.Generic;
using Overdue.Showing;

namespace Overdue.Unity.Sounds
{
    /// <summary>Follows the list of what is heard from frame to frame: what is new in it, and what is gone.</summary>
    internal sealed class Playbacks
    {
        private readonly Dictionary<HeardSound, Playback> listed = new Dictionary<HeardSound, Playback>();
        private readonly List<Playback> all = new List<Playback>();
        private readonly Clips clips;
        private readonly Sources sources;
        private long frame;

        public Playbacks(Clips clips, Sources sources)
        {
            this.clips = clips;
            this.sources = sources;
        }

        public void Follow(List<HeardSound> sounds)
        {
            frame++;
            foreach (HeardSound heard in sounds)
            {
                if (!listed.TryGetValue(heard, out Playback playback))
                {
                    playback = new Playback(heard, clips, sources);
                    listed.Add(heard, playback);
                    all.Add(playback);
                }

                playback.LastFrame = frame;
                playback.Follow();
            }

            EndOthers();
        }

        /// <summary>Unity has begun its sound anew: what is in the next list begins again, the rest is over.</summary>
        public void BeginAnew()
        {
            foreach (Playback playback in all)
            {
                playback.Forget();
            }
        }

        private void EndOthers()
        {
            for (int index = all.Count - 1; index >= 0; index--)
            {
                Playback playback = all[index];
                if (playback.LastFrame != frame && playback.End())
                {
                    listed.Remove(playback.Heard);
                    all.RemoveAt(index);
                }
            }
        }
    }
}

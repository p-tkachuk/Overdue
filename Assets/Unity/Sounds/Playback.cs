using Overdue.Showing;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>
    /// Makes Unity play one <see cref="HeardSound"/> from its first frame to its end. It has a source only while there
    /// is something to hear.
    /// </summary>
    internal sealed class Playback
    {
        // In seconds of its recording: one that is over with less than that left has come to its end by itself.
        private const float NEARLY_OVER = 0.2f;

        private readonly Clips clips;
        private readonly Sources sources;
        private SoundSource source;
        private bool isEnding;
        private bool isRunningOut;

        public Playback(HeardSound heard, Clips clips, Sources sources)
        {
            Heard = heard;
            this.clips = clips;
            this.sources = sources;
        }

        public HeardSound Heard { get; }

        /// <summary>The number of the last frame that had it in its list.</summary>
        public long LastFrame { get; set; }

        /// <summary>Does what the frame says. Called in each frame that has it in its list.</summary>
        public void Follow()
        {
            clips.Want(Heard.Sound);
            if (Heard.Loudness <= 0f)
            {
                Silence();
            }
            else if (source != null)
            {
                source.Change(Heard);
                if (Heard.IsLooped && Heard.Rate > 0f && !source.IsPlaying)
                {
                    // More was played at once than Unity can, and it has ended this one, which has no end.
                    Forget();
                    Begin();
                }
            }
            else if (Heard.Rate > 0f)
            {
                Begin();
            }
        }

        /// <summary>
        /// Called in each frame after the last that had it in its list, until it gives true: then nothing is left.
        /// </summary>
        public bool End()
        {
            if (!isEnding)
            {
                isEnding = true;
                isRunningOut = !Heard.IsLooped && Heard.Rate > 0f && Heard.Sound.Seconds - Heard.At < NEARLY_OVER;
            }

            bool isOver = !(isRunningOut && source != null && source.IsPlaying) && Silence();
            if (!isOver)
            {
                clips.Want(Heard.Sound);
            }

            return isOver;
        }

        /// <summary>Unity has begun its sound anew, and its sources are silent. The next frame begins again.</summary>
        public void Forget()
        {
            if (source != null)
            {
                sources.GiveBack(source);
                source = null;
            }
        }

        // Unity takes two frames for it: a sound that is stopped cracks, and one that is made softer does not.
        private bool Silence()
        {
            if (source != null && !source.IsSilent)
            {
                source.Silence();
                return false;
            }

            Forget();
            return true;
        }

        private void Begin()
        {
            AudioClip clip = clips.Get(Heard.Sound);
            if (clip == null)
            {
                return;
            }

            // Unity's clip may be shorter than its sound says, and Unity does not go behind its end.
            double sample = (double)Heard.At * clip.frequency;
            if (sample >= clip.samples)
            {
                if (!Heard.IsLooped)
                {
                    return;
                }

                sample = 0;
            }

            source = sources.Take();
            source.Begin(clip, (int)sample, Heard);
        }
    }
}

using System;
using Overdue.Sounds;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>The clip of a sound whose samples are there. It is made at once.</summary>
    internal sealed class WaveClip : KeptClip
    {
        public WaveClip(Sound sound, Action<string> log)
            : base(sound, log)
        {
        }

        public void Make()
        {
            if (Clip != null || IsBroken)
            {
                return;
            }

            if (Sound.Channels < 1 || Sound.Rate < 1 || Sound.Samples.Length < Sound.Channels)
            {
                Break("there is nothing in it.");
                return;
            }

            AudioClip clip = AudioClip.Create(
                Sound.Name, Sound.Samples.Length / Sound.Channels, Sound.Channels, Sound.Rate, false);
            clip.SetData(Sound.Samples, 0);
            Keep(clip, Sound.Samples.Length * (long)sizeof(float));
        }
    }
}

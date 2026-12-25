using System;
using Overdue.Showing;
using Overdue.Sounds;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>Makes the player hear what is in <see cref="Heard"/>, with Unity's sources and clips.</summary>
    public sealed class SoundOutput : ISoundOutput, IDisposable
    {
        private readonly Ear ear = new Ear();
        private readonly Sources sources = new Sources();
        private readonly Clips clips;
        private readonly Playbacks playbacks;
        private bool isAnew;
        private bool isOver;

        /// <param name="unpacked">
        /// A folder for what has to lie on the disk for a while. It is made when it is needed.
        /// </param>
        /// <param name="log">Takes a line about each sound that cannot be played.</param>
        public SoundOutput(string unpacked, Action<string> log)
        {
            clips = new Clips(unpacked, log);
            playbacks = new Playbacks(clips, sources);
            AudioSettings.OnAudioConfigurationChanged += OnBegunAnew;
        }

        public void Play(Heard heard)
        {
            if (isOver)
            {
                return;
            }

            if (isAnew)
            {
                isAnew = false;
                playbacks.BeginAnew();
                clips.BeginAnew();
            }

            clips.BeginFrame();
            ear.Put(heard.Ear);
            foreach (Sound sound in heard.Soon)
            {
                clips.Want(sound);
            }

            playbacks.Follow(heard.Sounds);
        }

        public void Drop()
        {
            if (!isOver)
            {
                clips.Drop();
            }
        }

        public void Dispose()
        {
            if (isOver)
            {
                return;
            }

            isOver = true;
            AudioSettings.OnAudioConfigurationChanged -= OnBegunAnew;
            sources.Dispose();
            clips.Dispose();
            ear.Dispose();
        }

        // Somebody has plugged in headphones, or taken them out.
        private void OnBegunAnew(bool isOtherDevice) => isAnew = true;
    }
}

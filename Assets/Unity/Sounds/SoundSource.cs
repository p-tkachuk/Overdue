using System;
using Overdue.Showing;
using Overdue.Unity.Space;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Sounds
{
    /// <summary>
    /// One of Unity's sources, which plays one sound at a time, just as loud as it is told and never softer. Unity is
    /// told only what has changed.
    /// </summary>
    internal sealed class SoundSource : IDisposable
    {
        private const float EVERYWHERE = 0f;
        private const float IN_SPACE = 1f;

        // When more is played at once than Unity can, what has the higher number is silent first.
        private const int FIRST = 0;
        private const int USUAL = 128;

        private readonly GameObject holder = Hidden.Make("Sound");
        private readonly AudioSource source;
        private float loudness;
        private float rate;
        private bool isInSpace;
        private MapVector place;
        private bool isStill;
        private bool isPaused;

        public SoundSource()
        {
            source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.reverbZoneMix = 0f;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0f, 1f, 1f));
            source.spatialBlend = EVERYWHERE;
            loudness = source.volume;
            rate = source.pitch;
        }

        /// <summary>Whether it was made silent, and not told otherwise since.</summary>
        public bool IsSilent => loudness <= 0f;

        /// <summary>Whether it has not come to the end of its clip.</summary>
        public bool IsPlaying => source.isPlaying;

        /// <param name="heard">Says how it is heard from the first moment on.</param>
        /// <param name="sample">Where in the clip it begins.</param>
        public void Begin(AudioClip clip, int sample, HeardSound heard)
        {
            isStill = false;
            isPaused = false;
            Change(heard);
            source.clip = clip;
            source.loop = heard.IsLooped;
            source.priority = heard.IsLooped ? FIRST : USUAL;
            source.timeSamples = sample;
            source.Play();
        }

        /// <summary>Makes it sound as this frame says.</summary>
        public void Change(HeardSound heard)
        {
            SetPlace(heard.Place);
            if (heard.Rate > 0f)
            {
                SetLoudness(heard.Loudness);
                SetRate(heard.Rate);
                GoOn();
            }
            else
            {
                StandStill();
            }
        }

        /// <summary>It is not heard any more from this frame on. It goes on all the same.</summary>
        public void Silence() => SetLoudness(0f);

        /// <summary>It is over, and can play another one.</summary>
        public void End()
        {
            source.Stop();
            source.clip = null;
        }

        public void Dispose() => Hidden.LetGo(holder);

        private void SetLoudness(float value)
        {
            if (value != loudness)
            {
                loudness = value;
                source.volume = value;
            }
        }

        private void SetPlace(MapVector? value)
        {
            if (value.HasValue != isInSpace)
            {
                isInSpace = value.HasValue;
                source.spatialBlend = isInSpace ? IN_SPACE : EVERYWHERE;
            }

            if (value is MapVector now && now != place)
            {
                place = now;
                holder.transform.position = MapSpace.ToUnityPosition(now);
            }
        }

        private void SetRate(float value)
        {
            if (value != rate)
            {
                rate = value;
                source.pitch = value;
            }
        }

        // A pause cracks, so it comes a frame later, when nothing is heard any more. Until then the rate of 0 holds it.
        private void StandStill()
        {
            Silence();
            SetRate(0f);
            if (isStill && !isPaused)
            {
                isPaused = true;
                source.Pause();
            }

            isStill = true;
        }

        private void GoOn()
        {
            isStill = false;
            if (isPaused)
            {
                isPaused = false;
                source.UnPause();
            }
        }
    }
}

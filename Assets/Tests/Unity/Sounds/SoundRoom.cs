using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Showing;
using Overdue.Sounds;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands for the rest of the program: it says what is heard, moves it on as the part Sounds does, and takes what
    /// Unity mixes instead of having it played. A frame here lasts a fiftieth of a second, however long it takes.
    /// </summary>
    internal sealed class SoundRoom : IDisposable
    {
        public const float FRAME = 0.02f;

        // However busy the computer is, something is unpacked by then, in seconds.
        private const double LONGEST_WAIT = 8;

        private readonly List<AudioListener> silenced = new List<AudioListener>();
        private bool isTaking;

        public SoundRoom()
        {
            foreach (AudioListener other in Resources.FindObjectsOfTypeAll<AudioListener>().Where(one => one.enabled))
            {
                other.enabled = false;
                silenced.Add(other);
            }

            Folder = Path.Combine(Path.GetFullPath("Temp"), "unpacked " + Guid.NewGuid().ToString("N"));
            Heard.Ear = new Eye(System.Numerics.Vector3.Zero, System.Numerics.Vector3.Zero, 90f);
            Output = OutputUnderTest.Make(Folder, Logged.Add);
            Take();
        }

        public ISoundOutput Output { get; }

        public Heard Heard { get; } = new Heard();

        /// <summary>What came out since the last <see cref="Listen"/> began.</summary>
        public MixedSound Mixed { get; } = new MixedSound();

        public List<string> Logged { get; } = new List<string>();

        /// <summary>The folder for what has to lie on the disk. It is not there at first.</summary>
        public string Folder { get; }

        /// <summary>Whether a frame takes as long as it lasts, for what Unity does beside the frames.</summary>
        public bool IsPaced { get; set; }

        /// <summary>The longest time that a frame took, in seconds.</summary>
        public double Longest { get; set; }

        /// <summary>Begins to take what is mixed. Unity plays it no more then.</summary>
        public void Take()
        {
            Time.captureDeltaTime = FRAME;
            isTaking = AudioRenderer.Start();
        }

        /// <summary>The other way round. Unity lets go of clips faster so.</summary>
        public void Leave()
        {
            if (isTaking)
            {
                AudioRenderer.Stop();
                Time.captureDeltaTime = 0f;
                isTaking = false;
            }
        }

        public HeardSound Begin(Sound sound, float loudness = 1f, bool isLooped = true, float at = 0f)
        {
            var heard = new HeardSound(sound, isLooped) { Loudness = loudness, At = at };
            Heard.Sounds.Add(heard);
            return heard;
        }

        public HeardSound BeginAt(Sound sound, float x, float y, float z = 0f)
        {
            HeardSound heard = Begin(sound);
            heard.Place = new System.Numerics.Vector3(x, y, z);
            return heard;
        }

        /// <summary>So many frames, of which <see cref="Mixed"/> then has the sound.</summary>
        public IEnumerator Listen(int frames)
        {
            Mixed.Clear();
            return Pass(frames);
        }

        /// <summary>
        /// Frames until one of the stairs is heard, for those that have to be unpacked. How long that takes depends on
        /// what else the computer does. After some seconds it is given up, and the test finds that nothing is heard.
        /// </summary>
        public IEnumerator PassUntilStairs()
        {
            double begun = EditorApplication.timeSinceStartup;
            do
            {
                yield return Listen(5);
            }
            while (MadeUpSounds.StairIn(Mixed) < 0 && EditorApplication.timeSinceStartup - begun < LONGEST_WAIT);
        }

        /// <summary>So many frames.</summary>
        public IEnumerator Pass(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                double begun = EditorApplication.timeSinceStartup;
                Output.Play(Heard);

                // The Editor has frames in which Unity's sound does not go on, and what was said now is not heard yet.
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
                Longest = Math.Max(Longest, EditorApplication.timeSinceStartup - begun);
                while (IsPaced && EditorApplication.timeSinceStartup - begun < FRAME)
                {
                    yield return null;
                }

                if (isTaking)
                {
                    TakeFrame();
                }

                MoveOn();
            }
        }

        public void Dispose()
        {
            Leave();
            (Output as IDisposable)?.Dispose();
            foreach (AudioListener other in silenced.Where(one => one != null))
            {
                other.enabled = true;
            }

            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }

        /// <summary>How many there are of a kind of Unity's objects, hidden ones too.</summary>
        public static int Count<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;

        private void TakeFrame()
        {
            int count = AudioRenderer.GetSampleCountForCaptureFrame();
            using var samples = new NativeArray<float>(count * 2, Allocator.Temp);
            AudioRenderer.Render(samples);
            for (int index = 0; index < count; index++)
            {
                Mixed.Left.Add(samples[2 * index]);
                Mixed.Right.Add(samples[2 * index + 1]);
            }
        }

        private void MoveOn()
        {
            Heard.Soon.Clear();
            for (int index = Heard.Sounds.Count - 1; index >= 0; index--)
            {
                HeardSound sound = Heard.Sounds[index];
                sound.At += FRAME * sound.Rate;
                if (sound.At < sound.Sound.Seconds)
                {
                    continue;
                }

                if (sound.IsLooped)
                {
                    sound.At -= sound.Sound.Seconds;
                }
                else
                {
                    Heard.Sounds.RemoveAt(index);
                }
            }
        }
    }
}

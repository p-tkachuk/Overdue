using System;
using Overdue.Cutscenes;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>
    /// Where a scene's camera was at the last two ticks, between which the view is shown. It knows that of all actors,
    /// as each of them can become the camera.
    /// </summary>
    internal sealed class CameraWay
    {
        private readonly IPlayback playback;
        private readonly bool isInSpace;
        private Eye[] before = new Eye[CutsceneLimits.ACTORS];
        private Eye[] now = new Eye[CutsceneLimits.ACTORS];

        // The actor who was the camera at the last tick. A script that has started again since can have another one.
        private int camera;

        // What the camera saw then.
        private Eye last;

        /// <param name="isInSpace">Whether what it sees counts as open space, see <see cref="SpaceScenes"/>.</param>
        public CameraWay(IPlayback playback, bool isInSpace)
        {
            this.playback = playback;
            this.isInSpace = isInSpace;
        }

        /// <summary>What the camera saw at the tick before the last one.</summary>
        public Eye Before { get; private set; }

        /// <summary>Begins where the script has everybody now.</summary>
        public void Begin()
        {
            Read();
            now.CopyTo(before, 0);
            Before = last;
        }

        /// <summary>
        /// Begins with what was seen before the script: with its first tick the view goes on from there.
        /// </summary>
        public void BeginFrom(Eye eye)
        {
            Array.Fill(now, eye);
            last = Before = eye;
        }

        /// <summary>One tick, after the script has gone on.</summary>
        public void Tick()
        {
            (before, now) = (now, before);
            Before = last;
            Read();
        }

        /// <param name="share">How far the time is from the last tick to the next, 0 to 1.</param>
        public Eye At(float share)
        {
            Eye from = before[camera];
            Eye to = now[camera];
            return new Eye(
                Between.Places(from.Place, to.Place, share), Between.Angles(from.Angles, to.Angles, share),
                Between.Numbers(from.FieldOfView, to.FieldOfView, share), isInSpace);
        }

        private void Read()
        {
            for (int actor = 0; actor < now.Length; actor++)
            {
                now[actor] = new Eye(playback.PlaceOf(actor), playback.AnglesOf(actor), playback.FieldOfView);
            }

            camera = playback.Camera;
            last = now[camera];
        }
    }
}

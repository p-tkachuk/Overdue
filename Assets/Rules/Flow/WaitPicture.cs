using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Flow
{
    /// <summary>What is seen while the next level is on its way.</summary>
    public sealed class WaitPicture : IWaitPicture
    {
        private const double SECONDS_OF_STEP = 0.5;

        private static readonly Vector4 BLACK = Vector4.UnitW;

        private readonly IPainter painter;
        private readonly IGameTexts texts;
        private readonly Clock clock;

        // Null before the first wait of the program.
        private IWaitFace face;

        // Since the first frame of the wait; null before it.
        private double? seconds;

        /// <param name="painter">Has the pictures and the letters.</param>
        /// <param name="texts">Asked for what is said before the first level.</param>
        /// <param name="clock">Says how much time has really passed.</param>
        public WaitPicture(IPainter painter, IGameTexts texts, Clock clock)
        {
            this.painter = painter;
            this.texts = texts;
            this.clock = clock;
        }

        public void Begin(Story story, bool isBetweenScenes)
        {
            face = FaceOf(story, isBetweenScenes);
            seconds = null;
        }

        public void Paint(List<Cutout> to)
        {
            // What the clock says in the first frame has passed before the wait.
            seconds = (seconds + clock.RealSeconds) ?? 0.0;
            to.Add(Cutout.OverAll(BLACK));
            face?.Paint(to, (int)(seconds.Value / SECONDS_OF_STEP));
        }

        private IWaitFace FaceOf(Story story, bool isBetweenScenes)
        {
            if (face == null)
            {
                return new FirstWait(painter, texts);
            }

            return isBetweenScenes ? new SceneWait(painter) : new MapWait(painter, story);
        }
    }
}

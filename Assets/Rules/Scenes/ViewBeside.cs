using System.Numerics;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>What would be seen without scenes, where a scene begins and to which one goes back.</summary>
    internal sealed class ViewBeside
    {
        private readonly Views views;
        private readonly SceneHold hold;
        private readonly Level level;
        private readonly ILeaderViewRun leaderView;

        // Whether a scene was over since the last frame, or in this one.
        private bool hasSceneEnded;

        public ViewBeside(Views views, SceneHold hold, Level level, ILeaderViewRun leaderView)
        {
            this.views = views;
            this.hold = hold;
            this.level = level;
            this.leaderView = leaderView;
        }

        /// <summary>The view of whoever has it when all scenes are left out.</summary>
        public Eye Now => views[hold.ViewBeside];

        /// <summary>
        /// From where a scene starts. Right after another one that is the leader himself, as nobody has worked out yet
        /// from where he is seen now.
        /// </summary>
        public Eye Start => hasSceneEnded && level.Leader != null
            ? new Eye(level.Leader.Place, new Vector3(0f, leaderView.Yaw, 0f), Now.FieldOfView) : Now;

        /// <summary>A scene is over, or was stopped.</summary>
        public void SceneEnded() => hasSceneEnded = true;

        /// <summary>A frame is over, and with it the player's own view has got over the last scene.</summary>
        public void EndFrame() => hasSceneEnded = false;
    }
}

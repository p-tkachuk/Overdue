using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>The way of the view from a scene that is over to the player's own.</summary>
    internal sealed class WayBack
    {
        // How far before a view the point lies that it looks at.
        private const float AHEAD = 1024f;

        private readonly ICutscenes cutscenes;
        private readonly IGlide glide;
        private readonly float fieldOfView;

        /// <param name="script">The one that is over. The view keeps its angle.</param>
        /// <param name="to">The view that is shown afterwards.</param>
        public WayBack(ICutscenes cutscenes, IPlayback script, Eye to)
        {
            this.cutscenes = cutscenes;
            fieldOfView = script.FieldOfView;
            glide = cutscenes.Glide(
                ViewOf(script.PlaceOf(script.Camera), script.AnglesOf(script.Camera)), ViewOf(to.Place, to.Angles),
                script.CameraRate, script.LookRate);
        }

        public Eye Eye
        {
            get
            {
                View now = glide.Now;
                return new Eye(now.Place, cutscenes.AnglesOf(now.Look - now.Place), fieldOfView);
            }
        }

        /// <summary>One frame.</summary>
        /// <returns>Whether it is over.</returns>
        public bool Step(float seconds) => glide.Step(seconds);

        private View ViewOf(Vector3 place, Vector3 angles) =>
            new View(place, place + cutscenes.DirectionOf(angles) * AHEAD);
    }
}

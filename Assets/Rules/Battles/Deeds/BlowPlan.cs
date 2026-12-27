using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// A blow as it was chosen: who strikes where, with what, and how it is shown. Made by <see cref="BlowPlans"/>, and
    /// the same from then on.
    /// </summary>
    internal sealed class BlowPlan
    {
        /// <param name="spot">The spot that is struck, whoever stands there.</param>
        public BlowPlan(Fighter by, Spot spot, Blow blow)
        {
            By = by;
            Spot = spot;
            Blow = blow;
        }

        public Fighter By { get; }

        public Spot Spot { get; }

        public Blow Blow { get; }

        /// <summary>The script that shows it when it lands or goes into the void.</summary>
        public string Script { get; set; }

        /// <summary>The script that shows it when somebody was struck at and not hit.</summary>
        public string ScriptOfMiss { get; set; }

        /// <summary>Whether it is shown with the view, and not beside the game.</summary>
        public bool HasView { get; set; }

        /// <summary>At whom it is shown; null for whoever is struck, or else the spot.</summary>
        public Entity Target { get; set; }

        /// <summary>Whether a ring that spreads from him shows the number of each whom it comes to.</summary>
        public bool IsShownByRing { get; set; }

        /// <summary>Who is stunned when all is over, whatever it has done to him; null for nobody.</summary>
        public Fighter Stunned { get; set; }
    }
}

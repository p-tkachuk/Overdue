using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Leading;
using Overdue.Levels;

namespace Overdue.Play
{
    /// <summary>
    /// The leader's share of a frame: he walks by the keys, the view goes after him, and the mouse points at what is
    /// before it.
    /// </summary>
    internal sealed class LeaderTurn
    {
        private readonly ILeaderWalk walk;
        private readonly ILeaderView view;
        private readonly ILeaderAhead ahead;

        // All null while there is no level.
        private ILeaderWalkRun walking;
        private ILeaderViewRun seeing;
        private ILeaderAheadRun pointing;
        private PeopleTurn others;

        public LeaderTurn(ILeaderWalk walk, ILeaderView view, ILeaderAhead ahead)
        {
            this.walk = walk;
            this.view = view;
            this.ahead = ahead;
        }

        /// <summary>
        /// Whether the mouse only turns the view: while the player moves him, or looks out of his eyes.
        /// </summary>
        public bool TurnsWithTheMouse => walking != null && (walking.IsLed || seeing.IsFromHisEyes);

        /// <summary>What the player pointed at last; null for nothing.</summary>
        public Entity PointedAt => pointing?.PointedAt;

        /// <summary>What the player points at in this level; null while there is none.</summary>
        public ILeaderAheadRun Ahead => pointing;

        /// <summary>Where he is seen from in this level; null while there is none.</summary>
        public ILeaderViewRun View => seeing;

        /// <summary>Who is too near to the view of him.</summary>
        public IReadOnlyList<Entity> Near => seeing?.Near ?? Array.Empty<Entity>();

        /// <summary>Whom the view of him does not show; null for nobody.</summary>
        public Entity Unseen => seeing?.Unseen;

        /// <param name="others">They are told whom he runs into.</param>
        public void Enter(Level level, PeopleTurn others)
        {
            this.others = others;
            walking = walk.Enter(level, others.Moving);
            seeing = view.Enter(level);
            pointing = ahead.Enter(level, others.Moving);
        }

        public void Leave()
        {
            walking = null;
            seeing = null;
            pointing = null;
            others = null;
        }

        /// <summary>From the next frame on this is his speed.</summary>
        public void Throw(Vector3 speed) => walking?.Throw(speed);

        public void Frame()
        {
            walking.Frame(seeing.Yaw);
            foreach (Entity met in walking.Met)
            {
                others.Meet(met);
            }

            seeing.Frame(walking.IsLed);
            pointing.Frame(TurnsWithTheMouse);
        }
    }
}

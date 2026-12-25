using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Has people walk from corner to corner, and do at each what it asks for.</summary>
    internal sealed class PathWalking
    {
        private readonly Level level;
        private readonly IRequests requests;
        private readonly Notebook notebook;
        private readonly Paths paths;
        private readonly Walking walking;
        private readonly Ways ways;
        private readonly WayWalking wayWalking;

        public PathWalking(
            Level level, IRequests requests, Notebook notebook, Paths paths, Walking walking, Ways ways,
            WayWalking wayWalking)
        {
            this.level = level;
            this.requests = requests;
            this.notebook = notebook;
            this.paths = paths;
            this.walking = walking;
            this.ways = ways;
            this.wayWalking = wayWalking;
        }

        /// <summary>
        /// Has him do what his corner asks for if he has come to it. Anything can have happened to him after that.
        /// </summary>
        public void Look(Entity who)
        {
            if (ways.Of(who) != null)
            {
                // First he goes to its end.
                return;
            }

            Corner corner = paths.Of(who.Walk.Corner);
            if (Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(corner.Entity.Place)) < corner.Reach)
            {
                Visit(who, corner);
            }
        }

        /// <summary>His step to his corner. Anything can have happened to him after that.</summary>
        /// <param name="step">His last step; nothing when he begins from rest.</param>
        public void Go(Entity who, Vector2 step)
        {
            Way way = ways.Of(who);
            if (way == null)
            {
                walking.Go(who, step, Goal.OfPath(who.Walk));
                return;
            }

            if (!way.IsOver)
            {
                wayWalking.Go(who, way, who.Walk.IsRunning, true);
            }

            if (way.IsOver && ways.IsOn(who, way)
                && (who.Walk.TurnsBackTo == null || Turns.Toward(who, who.Walk.TurnsBackTo.Value)))
            {
                Leave(who);
            }
        }

        /// <summary>Gives him another corner to go to, or none, straight from where he is.</summary>
        /// <param name="corner">Null when he has no path any more.</param>
        public void Give(Entity who, Entity corner)
        {
            who.Walk.Corner = corner;
            who.Walk.IsRunning = false;
            Leave(who);
        }

        // He is on no way to his corner any more. One on which he is for an errand he keeps.
        private void Leave(Entity who)
        {
            who.Walk.TurnsBackTo = null;
            if (who.Walk.Errand == null)
            {
                ways.Leave(who);
            }
        }

        // Does what a corner asks for. All that he goes on with is written before the line and the entry, so that
        // what they tell him counts.
        private void Visit(Entity who, Corner corner)
        {
            WalkState walk = who.Walk;
            notebook.Of(who).Trail.Forget();
            if (corner.Seconds > 0)
            {
                Waits.Begin(walk, level.Ticks, corner.Seconds, corner.Yaw);
                if (corner.Animation.Length > 0)
                {
                    who.Animation.Ask(new Act(corner.Animation, ActKind.Once));
                }
            }

            walk.Corner = corner.IsEnd ? null : corner.Leave().Entity;
            walk.IsRunning = !corner.IsEnd && corner.MakesRun;
            if (walk.Corner != null && walk.Corner != corner.Entity)
            {
                ways.SetOutAlong(who, corner.Entity.Place);
            }

            if (corner.Line.Length > 0)
            {
                requests.RunLine(corner.Line);
            }

            if (corner.Entry.Length > 0)
            {
                requests.RunEntry(corner.Entry);
            }
        }
    }
}

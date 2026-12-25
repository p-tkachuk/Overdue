using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Who is on which way through a net. The record only says that he is on one; so it is looked for anew when a level
    /// is taken up again, and when he has been elsewhere meanwhile.
    /// </summary>
    internal sealed class Ways
    {
        private readonly Level level;
        private readonly Notebook notebook;
        private readonly Nets nets;

        public Ways(Level level, Notebook notebook)
        {
            this.level = level;
            this.notebook = notebook;
            nets = new Nets(level);
        }

        /// <summary>Looks for a way to the place of his errand, and has him on it if there is one.</summary>
        public void SetOut(Entity who)
        {
            Errand errand = who.Walk.Errand;
            Way way = nets.Find(who.Place, errand.Place, 0f);
            if (way == null && who == level.Leader && !errand.IsStraight)
            {
                way = nets.FindThroughNew(who, errand.Place);
            }

            Take(who, way);
        }

        /// <summary>
        /// The same from a place to his corner. At its end he turns back to how he faces now.
        /// </summary>
        public void SetOutAlong(Entity who, Vector3 from)
        {
            Take(who, FindAlong(who, from));
            who.Walk.TurnsBackTo = who.Walk.IsOnWay ? who.Angles.Y : (float?)null;
        }

        /// <summary>The way on which he goes to the place of his errand, or else to his corner; or null.</summary>
        public Way Of(Entity who)
        {
            WalkState walk = who.Walk;
            bool isForErrand = walk.Errand != null;

            // An errand that is done now may have come between a way to his corner. Then only the yaw is left of that.
            if (!walk.IsOnWay && (isForErrand || walk.TurnsBackTo == null))
            {
                return null;
            }

            Notes notes = notebook.Of(who);
            if (notes.Way != null && notes.Way.IsNear(who.Place))
            {
                return notes.Way;
            }

            if (isForErrand)
            {
                SetOut(who);
            }
            else
            {
                Take(who, FindAlong(who, who.Place));
                walk.TurnsBackTo = walk.IsOnWay ? walk.TurnsBackTo : null;
            }

            return notes.Way;
        }

        /// <summary>Whether he is on a way still. Anything can happen to him at each step.</summary>
        public bool IsOn(Entity who, Way way) => who.Walk != null && notebook.Of(who).Way == way;

        /// <summary>He is on none any more.</summary>
        public void Leave(Entity who) => Take(who, null);

        private Way FindAlong(Entity who, Vector3 from) => nets.Find(from, who.Walk.Corner.Place, Nets.WidthOf(who));

        private void Take(Entity who, Way way)
        {
            notebook.Of(who).Way = way;
            who.Walk.IsOnWay = way != null;
            if (way != null)
            {
                way.LeftAt = who.Place;
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Chance;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Who walks in a level, and where each begins.</summary>
    internal sealed class Beginnings
    {
        // He begins at one of so many corners from the first on.
        private const int CHOICE = 8;

        private const float ABOVE = 1f;
        private const float DEEPEST = 256f;

        private readonly Paths paths;
        private readonly Footing footing;
        private readonly Dice dice;

        public Beginnings(Paths paths, Footing footing, Dice dice)
        {
            this.paths = paths;
            this.footing = footing;
            this.dice = dice;
        }

        /// <summary>Has all walk who have a path, or, in a level from a save, all who have something to do.</summary>
        public void Begin(Level level)
        {
            bool isFromSave = level.Entities.Any(entity => entity.Walk != null);
            foreach (Entity entity in level.Entities)
            {
                if (isFromSave ? entity.Walk != null && Tasks.HasSome(entity.Walk) : TryBegin(entity))
                {
                    entity.Take(Driver.Walk);
                }
            }
        }

        private bool TryBegin(Entity who)
        {
            Corner first = Tasks.CanWalk(who) && who.Kind.Speed > 0f
                ? paths.FirstOf(WalkWords.Text(who, WalkWords.TARGET))
                : null;
            if (first == null)
            {
                return false;
            }

            who.Walk = new WalkState { Corner = first.Entity };
            if (WalkWords.Number(who, "norandom") == 0 && WalkWords.Number(who, "random") == 0)
            {
                Place(who, first);
            }

            return true;
        }

        // Puts him to a corner of his way by chance, or to the next one after it that has room for him. When it comes
        // round to the one by chance he gives up, and stays where he is.
        private void Place(Entity who, Corner first)
        {
            Corner corner = first;
            for (int left = dice.Below(CHOICE); left > 0; left--)
            {
                Corner next = corner.Leave();

                // Who has to keep his corner stops there for good.
                left = next == corner ? 0 : left;
                corner = next;
            }

            Obstacles obstacles = Barriers.For(who);
            corner = corner.IsEnd ? first : corner;
            Corner start = corner;

            // Others may lead round among themselves, and never back to the start.
            var tried = new HashSet<Corner>();
            for (int left = CHOICE * paths.Count; left > 0; left--)
            {
                if (tried.Add(corner) && TryPut(who, corner, obstacles))
                {
                    return;
                }

                corner = corner.Leave();
                corner = corner.IsEnd ? first : corner;
                if (corner == start)
                {
                    return;
                }
            }
        }

        private bool TryPut(Entity who, Corner corner, in Obstacles obstacles)
        {
            Vector3 place = corner.Entity.Place;
            if (!footing.HasRoom(who, place, obstacles))
            {
                return false;
            }

            if (who.Kind.Nature != Nature.Flyer)
            {
                place = footing.LetDown(who, place + Vector3.UnitZ * ABOVE, DEEPEST, obstacles);
            }

            who.PutAt(place, who.Angles);
            who.Walk.Corner = corner.Entity;
            return true;
        }
    }
}

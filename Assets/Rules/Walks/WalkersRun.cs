using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>
    /// The walkers of a level: what each does in a tick. All that he goes on with is in the level's record.
    /// </summary>
    internal sealed class WalkersRun : IWalksRun
    {
        private const float TICKS_IN_SECOND = 10f;

        // How long he stands before a door that he has used.
        private const int TICKS_FOR_DOOR = 10;

        // After so many refused steps in a row he is put to his corner.
        private const int PATIENCE = 12;

        private const float PUSH = 4f;

        private readonly Level level;
        private readonly IMoversRun movers;
        private readonly IRequests requests;
        private readonly Holds holds;
        private readonly Paths paths;
        private readonly Course course;
        private readonly Legs legs;
        private readonly Rescue rescue;

        // The tick in which each was asked for last. Who was not in the last one was driven by somebody else.
        private readonly Dictionary<Entity, long> lastTicks = new Dictionary<Entity, long>();

        // The way of each to the corner to which he goes now. It is not in the record: who goes to and fro when a level
        // is taken up again only does so for a little longer.
        private readonly Dictionary<Entity, Trail> trails = new Dictionary<Entity, Trail>();

        public WalkersRun(Level level, IMoversRun movers, IRequests requests, Holds holds, Paths paths, Footing footing)
        {
            this.level = level;
            this.movers = movers;
            this.requests = requests;
            this.holds = holds;
            this.paths = paths;
            course = new Course(new Feelers(level.Space, footing));
            legs = new Legs(level, movers, footing);
            rescue = new Rescue(footing);
            foreach (Entity entity in level.Entities)
            {
                if (entity.Driver == Driver.Walk)
                {
                    lastTicks[entity] = level.Ticks;
                }
            }
        }

        /// <inheritdoc/>
        public void Tick(Entity who)
        {
            if (!IsMine(who))
            {
                return;
            }

            Vector2 step = TakeLastStep(who);
            if (who.Walk.StandsUntil > 0)
            {
                Waits.GoOn(who, level.Ticks);
            }
            else if (CanGo(who))
            {
                Corner corner = paths.Of(who.Walk.Corner);
                float left = Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(corner.Entity.Place));
                if (left < corner.Reach)
                {
                    Visit(who, corner);
                }

                if (IsMine(who) && CanGo(who))
                {
                    Go(who, step);
                }
            }

            if (IsMine(who) && !Tasks.HasSome(who.Walk))
            {
                who.LetGo(Driver.Walk);
            }
        }

        /// <inheritdoc/>
        public void Push(Entity met, Entity by)
        {
            Vector3 way = met.Place - by.Place;
            float length = way.Length();
            if (!Tasks.CanWalk(met) || WalkWords.Text(met, WalkWords.TARGET).Length == 0 || met.Driver > Driver.Walk
                || !(length > 0f))
            {
                return;
            }

            Vector2 step = Yaws.Ground(way) * (PUSH / length);
            Foothold hold = legs.Step(met, step, met.Angles.Y, Barriers.ForPushed(met));
            if (hold.IsThere)
            {
                legs.Touch(met);
            }
            else
            {
                TryUseDoor(met, hold.Door);
            }
        }

        // Whether he is in the level, and nobody else has him.
        private bool IsMine(Entity who) =>
            who.Walk != null && who.Driver == Driver.Walk && level.Find(who.Number) == who;

        // Whether he goes to his corner now, and does not stand for any reason.
        private bool CanGo(Entity who)
        {
            WalkState walk = who.Walk;
            return walk.Corner != null && walk.StandsUntil == 0 && !walk.IsKept && walk.DoorUntil <= level.Ticks
                && holds.Of(Things.Leader) != Holder.Battle;
        }

        // The step that he goes on from. Until he makes the next one he stands.
        private Vector2 TakeLastStep(Entity who)
        {
            bool wasMine = lastTicks.TryGetValue(who, out long last) && last == level.Ticks - 1;
            lastTicks[who] = level.Ticks;
            Vector2 step = wasMine ? Yaws.Ground(who.Velocity) / TICKS_IN_SECOND : Vector2.Zero;
            who.Velocity = Vector3.Zero;
            return step;
        }

        // Does what a corner asks for. All that he goes on with is written before the line and the entry, so that
        // what they tell him counts.
        private void Visit(Entity who, Corner corner)
        {
            WalkState walk = who.Walk;
            TrailOf(who).Forget();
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

            if (corner.Line.Length > 0)
            {
                requests.RunLine(corner.Line);
            }

            if (corner.Entry.Length > 0)
            {
                requests.RunEntry(corner.Entry);
            }
        }

        private void Go(Entity who, Vector2 step)
        {
            WalkState walk = who.Walk;
            walk.DoorUntil = 0;
            Vector2 next = course.Next(who, step, walk.Corner.Place, out Hindrance met);
            if (GoesToAndFro(who, met) && rescue.TryPutAt(who, walk.Corner.Place))
            {
                walk.Refused = 0;
                return;
            }

            Foothold hold = legs.Step(who, next, Yaws.Of(next), Barriers.For(who));
            if (hold.IsThere)
            {
                walk.Refused = 0;
                who.Velocity = new Vector3(next * TICKS_IN_SECOND, 0f);
                legs.Touch(who);
            }
            else if (Barriers.IsOpenDoor(hold.Door) || !TryUseDoor(who, hold.Door))
            {
                // An open door is like a wall: to use it once more would only keep it where it is.
                walk.Refused++;
                if (walk.Refused % PATIENCE == 0 && rescue.TryPutAt(who, walk.Corner.Place))
                {
                    walk.Refused = 0;
                }
            }
        }

        // Whether he does so between walls alone, and would do it for good.
        private bool GoesToAndFro(Entity who, Hindrance met)
        {
            Trail trail = TrailOf(who);

            // Where he goes round somebody does not count. What he has noticed before stays, as he may meet them again
            // and again.
            if (met == Hindrance.Somebody || (met == Hindrance.None && trail.IsEmpty) || !trail.Follow(who.Place))
            {
                return false;
            }

            trail.Forget();
            return true;
        }

        private Trail TrailOf(Entity who)
        {
            if (!trails.TryGetValue(who, out Trail trail))
            {
                trail = new Trail();
                trails.Add(who, trail);
            }

            return trail;
        }

        // Uses the door that kept him from a step, if it opens for everybody, and has him wait for it. One who has no
        // record goes nowhere, and has nothing to wait for.
        private bool TryUseDoor(Entity who, Entity door)
        {
            if (door == null || !Barriers.IsDoorForAll(door))
            {
                return false;
            }

            if (who.Walk != null)
            {
                who.Walk.DoorUntil = level.Ticks + TICKS_FOR_DOOR;
            }

            movers.Use(door, who);
            return true;
        }
    }
}

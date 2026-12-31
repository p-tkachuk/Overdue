using System.Numerics;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>
    /// The walkers of a level: takes what others ask of them, and decides what each does in a tick. All that he goes on
    /// with is in the level's record.
    /// </summary>
    internal sealed class WalkersRun : IWalksRun
    {
        private const float PUSH = 4f;

        // How near he has to come to the corner of a path to which he is sent.
        private const float REACH_OF_CORNER = 33f;

        // So many ticks what a leader was given waits for somebody to have him again.
        private const int LONGEST_REST = 100;

        private readonly Level level;
        private readonly Holds holds;
        private readonly Notebook notebook = new Notebook();
        private readonly Paths paths;
        private readonly Legs legs;
        private readonly Doors doors;
        private readonly PathWalking pathWalking;
        private readonly Errands errands;
        private readonly Following following;

        public WalkersRun(Level level, IMoversRun movers, IRequests requests, Holds holds, Paths paths, Footing footing)
        {
            this.level = level;
            this.holds = holds;
            this.paths = paths;
            legs = new Legs(level, movers, footing);
            doors = new Doors(level, movers);
            var ways = new Ways(level, notebook);
            var wayWalking = new WayWalking(footing, legs, doors);
            var course = new Course(new Feelers(level.Space, footing));
            var rescue = new Rescue(footing);
            var walking = new Walking(level, notebook, course, footing, legs, doors, rescue);
            pathWalking = new PathWalking(level, requests, notebook, paths, walking, ways, wayWalking);
            errands = new Errands(level, notebook, walking, ways, wayWalking, rescue);
            following = new Following(level, notebook, footing);
            foreach (Entity entity in level.Entities)
            {
                if (IsMine(entity))
                {
                    notebook.Of(entity).LastTick = level.Ticks;
                }
            }
        }

        /// <inheritdoc/>
        public void Tick(Entity who)
        {
            following.Note();
            if (!IsMine(who))
            {
                return;
            }

            if (IsThePlayers(who))
            {
                Rest(who);
                return;
            }

            notebook.Of(who).Rested = 0;

            Driver driver = who.Driver;
            Vector2 step = TakeLastStep(who);
            switch (FirstDutyOf(who))
            {
                case Duty.Wait:
                    if (Waits.GoOn(who, level.Ticks))
                    {
                        NoteTurn(who);
                    }

                    break;
                case Duty.Errand:
                    errands.GoOn(who, step);
                    break;
                case Duty.Follow:
                    following.GoOn(who);
                    break;
                case Duty.Path:
                    pathWalking.Look(who);
                    if (IsMine(who) && who.Driver == driver && FirstDutyOf(who) == Duty.Path)
                    {
                        pathWalking.Go(who, step);
                    }

                    break;
            }

            LetGoIfDone(who);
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
                doors.TryUse(met, hold.Door);
            }
        }

        /// <inheritdoc/>
        public void Send(Entity who, Errand errand, bool isAtOnce = true)
        {
            Take(who);
            errands.Give(who, errand);
            if (isAtOnce)
            {
                Waits.BreakOff(who.Walk);
            }
        }

        /// <inheritdoc/>
        public bool SendAlong(Entity who, string corner)
        {
            Entity first = paths.Find(corner);
            if (first == null)
            {
                return false;
            }

            EndTalk(who);
            Take(who);
            pathWalking.Give(who, first);
            who.Walk.IsKept = false;
            who.Animation.Clear();
            errands.Give(who, new Errand { Place = first.Place, Reach = REACH_OF_CORNER });
            return true;
        }

        /// <inheritdoc/>
        public void Stand(Entity who, float seconds, float? yaw = null)
        {
            Take(who);
            bool isAtEnd = seconds < 0f;
            if (isAtEnd)
            {
                pathWalking.Give(who, null);
            }

            Waits.Begin(who.Walk, level.Ticks, isAtEnd ? Waits.AT_END : seconds, yaw);
        }

        /// <inheritdoc/>
        public void Follow(Entity who, Entity whom, float distance)
        {
            if (whom != null)
            {
                EndTalk(who);
                Take(who);
                following.Begin(who, whom, distance);
                LetGoIfDone(whom);
            }
            else if (who.Walk != null)
            {
                following.End(who);
                LetGoIfDone(who);
            }
        }

        /// <inheritdoc/>
        public void Stop(Entity who)
        {
            if (who.Walk == null)
            {
                return;
            }

            following.End(who);
            errands.Give(who, null);
            pathWalking.Give(who, null);
            Waits.BreakOff(who.Walk);
            who.Walk.DoorUntil = 0;
            who.Walk.Refused = 0;

            // The speed of a leader whom the player walks meanwhile is the player's.
            bool wentByTicks = who.Driver == Driver.Walk && notebook.Of(who).Rested == 0;
            who.Velocity = wentByTicks ? Vector3.Zero : who.Velocity;
            LetGoIfDone(who);
        }

        /// <inheritdoc/>
        public bool Turn(Entity who, float yaw)
        {
            NoteTurn(who);
            return Turns.Toward(who, yaw);
        }

        // Who follows him goes after a turn as after a step, also after one by nothing.
        private void NoteTurn(Entity who) => notebook.Of(who).WentIn = level.Ticks;

        // He has something to do from now on.
        private void Take(Entity who)
        {
            notebook.Of(who).Rested = 0;
            who.Walk ??= new WalkState();
            who.Take(Driver.Walk);
        }

        // A talk would come before the path, and before the one whom he is to follow.
        private static void EndTalk(Entity who)
        {
            who.Talk = null;
            who.LetGo(Driver.Talk);
        }

        private static void LetGoIfDone(Entity who)
        {
            if (who.Walk != null && !Tasks.HasSome(who.Walk))
            {
                who.LetGo(Driver.Walk);
            }
        }

        // Whether his ticks are asked of this part, which a battle does too, and he is in the level.
        private bool IsMine(Entity who) =>
            who.Walk != null && (who.Driver == Driver.Walk || who.Driver == Driver.Battle)
            && level.Find(who.Number) == who;

        // A dialog may let go of the leader before he has done what it told him. He goes by the keys then, and all that he
        // was told waits until somebody has him again.
        private bool IsThePlayers(Entity who) => who == level.Leader && holds.Of(Things.Leader) == Holder.Walking;

        // The game has no such thing as the end of it: there a script that waits for him stands still until somebody has
        // him again, which may be never. Here it goes on after a while, and he stays the player's.
        private void Rest(Entity who)
        {
            errands.Rest(who);
            if (++notebook.Of(who).Rested < LONGEST_REST || level.Ticks < who.Walk.StandsUntil)
            {
                return;
            }

            if (who.Walk.StandsUntil > 0)
            {
                Waits.Finish(who.Walk);
            }
            else if (who.Walk.Errand != null)
            {
                errands.Finish(who);
            }

            LetGoIfDone(who);
        }

        private Duty FirstDutyOf(Entity who) =>
            Tasks.FirstOf(who.Walk, level.Ticks, holds.Of(Things.Leader) == Holder.Battle);

        // The step that he goes on from. Until he makes the next one he stands.
        private Vector2 TakeLastStep(Entity who)
        {
            Notes notes = notebook.Of(who);
            Vector2 step = notes.LastTick == level.Ticks - 1 ? Legs.StepOf(who.Velocity) : Vector2.Zero;
            notes.LastTick = level.Ticks;
            who.Velocity = Vector3.Zero;
            who.Walk.DoorUntil = who.Walk.DoorUntil > level.Ticks ? who.Walk.DoorUntil : 0;
            return step;
        }
    }
}

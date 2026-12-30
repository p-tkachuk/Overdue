using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Movers
{
    /// <summary>
    /// Moves bodies by a step, all of them or none, and takes along who stands on them. Only the leader can stop them,
    /// so he is seen to first: when he does, nobody else has been moved yet.
    /// </summary>
    internal sealed class Carriage
    {
        /// <summary>What <see cref="Move(List{Step})"/> says when nobody stops anything.</summary>
        public const int NOBODY = -1;

        // Who stands on something is stopped by it when he is lowered by so much.
        private const float LOWERED = 0.25f;

        // From so high he is set down at his new place, and there he needs room.
        private const float SET_DOWN_FROM = 12;

        // Whom a body is in no farther than this it only slides away under.
        private const float SLIDES_AWAY = 1;

        // How far around a body those are looked for who may stand on it.
        private const float AROUND = 1;

        private const Matter FOR_ALL = Matter.Solid | Matter.Window;

        private readonly Level level;
        private readonly People people;
        private readonly List<Entity> near = new List<Entity>();
        private readonly List<(Entity Who, int Step)> riders = new List<(Entity, int)>();
        private readonly List<Step> one = new List<Step>(1);

        // Lets through every entity but one.
        private readonly Predicate<Entity> isAnother;
        private Entity sought;

        public Carriage(Level level, People people)
        {
            this.level = level;
            this.people = people;
            isAnother = entity => entity != sought;
        }

        /// <summary>Moves a single body.</summary>
        /// <returns>Whether it went; if not, the leader is in the way.</returns>
        public bool Move(in Step step)
        {
            one.Clear();
            one.Add(step);
            return Move(one) == NOBODY;
        }

        /// <summary>Moves bodies that go together.</summary>
        /// <returns>The index of the one that the leader stops, and with it all; else <see cref="NOBODY"/>.</returns>
        public int Move(List<Step> steps)
        {
            riders.Clear();
            for (int index = 0; index < steps.Count; index++)
            {
                TakeOn(steps[index], index);
            }

            foreach (Step step in steps)
            {
                step.Body.MoveTo(step.To.Place, step.To.Angles);
            }

            foreach ((Entity who, int step) in riders)
            {
                if (who == level.Leader && !CarryLeader(who, steps[step]))
                {
                    PutBack(steps);
                    return step;
                }
            }

            foreach ((Entity who, int step) in riders)
            {
                if (who != level.Leader)
                {
                    SetDown(who, steps[step], LowerTo(who, steps[step]));
                }
            }

            return NOBODY;
        }

        // Finds who stands on a body before it goes. Whoever walks behind the leader is in nobody's way, and so he is not
        // among them: in the game too no lift carries him. He stays where he is until the leader walks on.
        private void TakeOn(in Step step, int index)
        {
            if (step.IsNowhere)
            {
                return;
            }

            Entity body = step.Body;
            Vector3 lowest = body.Lowest;
            Vector3 highest = body.Highest;
            if (body.Angles != Vector3.Zero)
            {
                // Its box does not turn with it, so all that it can reach counts.
                float reach = Vector3.Max(Vector3.Abs(lowest), Vector3.Abs(highest)).Length();
                lowest = new Vector3(-reach);
                highest = new Vector3(reach);
            }

            var around = new Vector3(AROUND);
            people.Find(body.Place + lowest - around, body.Place + highest + around, near);
            foreach (Entity who in near)
            {
                if (who.Driver != Driver.Scene && !IsTakenOn(who) && StandsOn(who, body))
                {
                    riders.Add((who, index));
                }
            }
        }

        private bool IsTakenOn(Entity who)
        {
            foreach ((Entity rider, _) in riders)
            {
                if (rider == who)
                {
                    return true;
                }
            }

            return false;
        }

        private bool StandsOn(Entity who, Entity body)
        {
            Meeting below = MoveHim(who, who.Place, who.Place - new Vector3(0, 0, LOWERED));
            if (below.IsStopped)
            {
                return below.Entity == body;
            }

            return !below.BeginsInMap && below.BeginsIn != null
                && (below.BeginsIn == body || IsIn(who, who.Place, body));
        }

        // Whether he does not stop it. He may stay behind.
        private bool CarryLeader(Entity leader, in Step step)
        {
            Meeting way = LowerTo(leader, step);
            if (!way.BeginsInside)
            {
                SetDown(leader, step, way);
                return true;
            }

            return !IsIn(leader, leader.Place + new Vector3(0, 0, SLIDES_AWAY), step.Body);
        }

        // From above to where the body takes him. It has gone there already.
        private Meeting LowerTo(Entity who, in Step step)
        {
            Vector3 place = step.From.Carry(who.Place, step.To);
            return MoveHim(who, place + new Vector3(0, 0, SET_DOWN_FROM), place);
        }

        private static void SetDown(Entity who, in Step step, in Meeting way) =>
            who.MoveTo(way.Place, who.Angles + new Vector3(0, step.To.Angles.Y - step.From.Angles.Y, 0));

        private static void PutBack(List<Step> steps)
        {
            foreach (Step step in steps)
            {
                step.Body.MoveTo(step.From.Place, step.From.Angles);
            }
        }

        private Meeting MoveHim(Entity who, Vector3 from, Vector3 to)
        {
            Matter stops = StopsHim(who);
            return level.Space.Move(from, to, who.Lowest, who.Highest, new Obstacles(stops, stops, who));
        }

        private bool IsIn(Entity who, Vector3 place, Entity body)
        {
            sought = body;
            var onlyThat = new Obstacles(Matter.None, StopsHim(who), who, isAnother);
            return level.Space.Move(place, place, who.Lowest, who.Highest, onlyThat).BeginsIn != null;
        }

        private Matter StopsHim(Entity who) =>
            FOR_ALL | (who == level.Leader ? Matter.PlayerFence : Matter.CharacterFence);
    }
}

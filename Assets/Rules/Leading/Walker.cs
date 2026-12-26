using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Leading
{
    /// <summary>Moves him for a frame: over the ground, through the air, or out of what he is in.</summary>
    internal sealed class Walker
    {
        // A frame is cut into strides of at most so many seconds. A little more than a sixtieth, which stays whole.
        private const float LONGEST_STRIDE = 0.017f;

        // What is left of a stride is over when it is shorter than this, in seconds.
        private const float NO_TIME = 0.00001f;

        // How often he may run into something in one stride.
        private const int MOST_TURNS = 8;

        // Who began at rest and is stopped before he has come further than this has not moved at all.
        private const float NOWHERE = 0.01f;

        // How far he feels for what he pushes against, or creeps towards.
        private const float ARM = 0.1f;

        private readonly Room room = new Room();
        private readonly Contacts contacts = new Contacts();
        private readonly List<Entity> met;
        private readonly OverGround overGround;
        private readonly WayOut wayOut;

        private Vector3 place;
        private Vector3 speed;
        private Footing ground;

        /// <param name="met">Gets everybody who stops him, on whom he stands or in whom he is, each once.</param>
        public Walker(List<Entity> met)
        {
            this.met = met;
            overGround = new OverGround(room);
            wayOut = new WayOut(room);
        }

        /// <summary>Moves him on, and writes where he is and how fast into his record.</summary>
        /// <param name="angles">How he is turned from now on.</param>
        public void Move(Entity him, ISpace space, in Push push, Vector3 angles, float seconds)
        {
            room.Enter(space, him);
            place = him.Place;
            speed = him.Velocity;
            ground = room.Under(place, out Meeting begin);

            // Somebody can have walked into him, or a door has shut on him.
            Meet(begin.BeginsIn);
            if (begin.BeginsInside)
            {
                MoveInside(push, seconds, begin.BeginsInMap);
            }
            else
            {
                MoveFreely(push, seconds);
            }

            if (!push.IsNone)
            {
                StandWhereHeld(push.Way);
                Feel(push.Way);
            }

            Meet(ground.Entity);
            bool standsStill = him.Velocity == Vector3.Zero && speed == Vector3.Zero
                && Vector3.DistanceSquared(place, him.Place) < NOWHERE * NOWHERE;
            him.StepTo(standsStill ? him.Place : place, angles);
            him.Velocity = speed;
        }

        private void MoveInside(in Push push, float seconds, bool isInMap)
        {
            if (push.IsNone)
            {
                speed = Vector3.Zero;
                return;
            }

            if (wayOut.TryFind(place, push.Way, out place))
            {
                ground = room.Under(place, out _);
                MoveFreely(push, seconds);
                return;
            }

            // It does not stop who begins in it.
            room.GoThrough();
            if (isInMap && !ground.Holds)
            {
                // What he is in may be the ground, so he must not fall.
                MoveLevel(push, seconds);
            }
            else
            {
                MoveFreely(push, seconds);
            }
        }

        private void MoveFreely(in Push push, float seconds)
        {
            int strides = Math.Max(1, (int)MathF.Ceiling(seconds / LONGEST_STRIDE));
            for (int stride = 0; stride < strides; stride++)
            {
                float left = seconds / strides;
                for (int turn = 0; turn < MOST_TURNS && left > NO_TIME; turn++)
                {
                    contacts.Clear();
                    left = ground.Holds && speed.Z <= Pace.LIFTS_OFF ? Walk(push, left) : Fly(push, left);
                }
            }
        }

        // Goes on over the ground, until the time is over or the ground is.
        private float Walk(in Push push, float seconds)
        {
            speed.Z = 0f;
            for (int turn = 0; turn < MOST_TURNS && seconds > NO_TIME; turn++)
            {
                Vector3 after = Pace.OnGround(speed, push, seconds, contacts, out Vector3 way);
                Stretch stretch = way == Vector3.Zero
                    ? new Stretch(place, ground, 1f)
                    : overGround.Go(place, way, ground);
                place = stretch.Place;
                ground = stretch.Ground;
                if (stretch.Share >= 1f)
                {
                    speed = after;
                    return 0f;
                }

                float gone = seconds * stretch.Share;
                speed = Pace.OnGround(speed, push, gone, contacts, out _);
                seconds -= gone;
                if (!ground.Holds)
                {
                    return seconds;
                }

                if (stretch.IsStopped)
                {
                    RunInto(stretch.Side, stretch.Entity);
                }
            }

            return 0f;
        }

        // Goes on through the air, until the time is over or he lands.
        private float Fly(in Push push, float seconds)
        {
            ground = default;
            for (int turn = 0; turn < MOST_TURNS && seconds > NO_TIME; turn++)
            {
                Vector3 after = Pace.InAir(speed, push, seconds, contacts, out Vector3 way);
                Meeting flight = room.Move(place, place + way);
                place = flight.Place;
                if (!flight.IsStopped)
                {
                    speed = after;
                    break;
                }

                float gone = seconds * flight.Share;
                speed = Pace.InAir(speed, push, gone, contacts, out _);
                seconds -= gone;
                bool canStand = speed.Z <= Pace.LIFTS_OFF;
                if (canStand && Footing.IsFlat(flight.Normal))
                {
                    ground = new Footing(flight);
                    return seconds;
                }

                if (!Footing.IsFlat(flight.Normal) && overGround.TryStepOn(ref place, way, out Footing step))
                {
                    if (canStand)
                    {
                        ground = step;
                        return seconds;
                    }
                }
                else
                {
                    RunInto(flight.Normal, flight.Entity);
                }
            }

            if (speed.Z <= 0f)
            {
                PutDown();
            }

            return 0f;
        }

        private void PutDown()
        {
            Meeting down = room.LookDown(place, Room.DROP);
            if (Footing.IsFlat(down.Normal))
            {
                place = down.Place;
                ground = new Footing(down);
                speed.Z = 0f;
            }
        }

        // Goes through what he is in without leaving his height.
        private void MoveLevel(in Push push, float seconds)
        {
            speed.Z = 0f;
            contacts.Clear();
            for (int turn = 0; turn < MOST_TURNS && seconds > NO_TIME; turn++)
            {
                Vector3 after = Pace.OnGround(speed, push, seconds, contacts, out Vector3 way);
                Meeting move = room.Move(place, place + way);
                place = move.Place;
                if (!move.IsStopped)
                {
                    speed = after;
                    return;
                }

                float gone = seconds * move.Share;
                speed = Pace.OnGround(speed, push, gone, contacts, out _);
                seconds -= gone;
                var side = new Vector3(move.Normal.X, move.Normal.Y, 0f);
                RunInto(side == Vector3.Zero ? -push.Way : Vector3.Normalize(side), move.Entity);
            }
        }

        private void RunInto(Vector3 side, Entity entity)
        {
            contacts.Add(side);
            speed = Pace.RunInto(speed, contacts);
            Meet(entity);
        }

        // Straight against a wall and in a corner he stands. In a wide corner he comes upon one side and then upon the
        // other, never upon both, and would go to and fro between them by less than can be seen: so it is looked for.
        private void StandWhereHeld(Vector3 way)
        {
            if (!ground.Holds || contacts.IsNone || speed == Vector3.Zero || speed.Length() >= Pace.CREEPS)
            {
                return;
            }

            if (!contacts.Hold(way))
            {
                Stretch ahead = overGround.Go(place, Vector3.Normalize(speed) * ARM, ground);
                if (!ahead.IsStopped)
                {
                    return;
                }

                contacts.Add(ahead.Side);
            }

            speed = contacts.Hold(way) ? Vector3.Zero : speed;
        }

        // Who pushes against something so gently that he was not moved into it in this frame meets it all the same.
        private void Feel(Vector3 way)
        {
            if (!room.HasTrunk)
            {
                return;
            }

            Meeting arm = room.MoveTrunk(place, place + way * ARM);
            if (arm.IsStopped && !Footing.IsFlat(arm.Normal))
            {
                Meet(arm.Entity);
            }
        }

        private void Meet(Entity entity)
        {
            if (entity != null && !met.Contains(entity))
            {
                met.Add(entity);
            }
        }
    }
}

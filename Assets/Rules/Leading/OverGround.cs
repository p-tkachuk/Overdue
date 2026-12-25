using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Leading
{
    /// <summary>
    /// Takes him over the ground, up and down with it. His trunk is carried along, and where it has come to the legs
    /// are let down: what they find is where he stands.
    /// </summary>
    internal sealed class OverGround
    {
        // How often he may look again from where he has come to, on one way.
        private const int MOST_LOOKS = 8;

        // Who has come no further than this has not got on.
        private const float NOTHING = 0.05f;

        // How far he puts his foot onto a low step that something he cannot stand on follows.
        private const float TOE = 0.25f;

        // How far he is lifted off a slope that his box has grazed as it was moved along it.
        private const float CLEAR = 0.01f;

        private readonly Room room;

        public OverGround(Room room)
        {
            this.room = room;
        }

        /// <summary>Goes a level way from ground on which he stands, as far as it lets him.</summary>
        public Stretch Go(Vector3 place, Vector3 way, Footing ground)
        {
            float gone = 0f;
            float clear = 0f;
            for (int look = 0; look < MOST_LOOKS; look++)
            {
                Vector3 left = way * (1f - gone);
                float slope = ground.RiseAlong(left);
                Meeting trunk = room.MoveTrunk(place, place + left + new Vector3(0f, 0f, MathF.Min(0f, slope)));
                Footing found = room.LetDown(trunk.Place, place.Z, out Vector3 there);
                // Without anything to stand on he stays as high as he is, and slips or falls from there.
                bool isEdge = !found.Holds && there.Z <= trunk.Place.Z;
                bool fits = room.Fits(isEdge ? trunk.Place : there);
                bool hasGotOn = Vector3.DistanceSquared(place, there) > NOTHING * NOTHING;
                if (fits && found.Holds && (hasGotOn || room.HasTrunk || !trunk.IsStopped))
                {
                    place = there;
                    ground = found;
                    gone += trunk.Share * (1f - gone);
                    if (!trunk.IsStopped)
                    {
                        return new Stretch(place, ground, 1f);
                    }

                    if (!hasGotOn)
                    {
                        return new Stretch(place, ground, gone, SideOf(trunk.Normal, ground, left), trunk.Entity);
                    }
                }
                else if (fits && isEdge)
                {
                    gone += trunk.Share * (1f - gone);
                    return new Stretch(trunk.Place, default, trunk.IsStopped ? gone : 1f);
                }
                else
                {
                    Vector3 along = left + new Vector3(0f, 0f, slope) + ground.Normal * clear;
                    Meeting whole = room.Move(place, place + along);
                    place = whole.Place;
                    gone += whole.Share * (1f - gone);
                    if (!whole.IsStopped)
                    {
                        return PutDown(place);
                    }

                    if (Footing.IsFlat(whole.Normal))
                    {
                        ground = new Footing(whole);
                        clear = CLEAR;
                    }
                    else if (TryStepOn(ref place, left, out Footing step))
                    {
                        ground = step;
                        gone = MathF.Min(1f, gone + TOE / way.Length());
                        if (gone == 1f)
                        {
                            return new Stretch(place, ground, 1f);
                        }
                    }
                    else
                    {
                        return new Stretch(place, ground, gone, SideOf(whole.Normal, ground, left), whole.Entity);
                    }
                }
            }

            return new Stretch(place, ground, gone);
        }

        /// <summary>Sets a foot on something low right before him.</summary>
        /// <param name="way">Which way that is.</param>
        /// <returns>False if there is nothing that he can get up on; he then stays where he is.</returns>
        public bool TryStepOn(ref Vector3 place, Vector3 way, out Footing step)
        {
            step = default;
            var level = new Vector3(way.X, way.Y, 0f);
            float length = level.Length();
            if (length == 0f)
            {
                return false;
            }

            Meeting trunk = room.MoveTrunk(place, place + level * (TOE / length));
            if (trunk.IsStopped)
            {
                return false;
            }

            step = room.LetDown(trunk.Place, place.Z, out Vector3 there);
            if (!step.Holds || there.Z <= place.Z || !room.Fits(there))
            {
                return false;
            }

            place = there;
            return true;
        }

        private Stretch PutDown(Vector3 place)
        {
            Meeting down = room.LookDown(place, Room.DROP);
            return Footing.IsFlat(down.Normal)
                ? new Stretch(down.Place, new Footing(down), 1f)
                : new Stretch(place, default, 1f);
        }

        // Which way a surface faces for who goes along the ground: level, and across the line where the two meet.
        private static Vector3 SideOf(Vector3 normal, Footing ground, Vector3 way)
        {
            float lean = normal.Z / ground.Normal.Z;
            var side = new Vector3(normal.X - lean * ground.Normal.X, normal.Y - lean * ground.Normal.Y, 0f);
            // One that has no such line, as a low ceiling over a floor, is straight across his way.
            return Vector3.Normalize(Vector3.Dot(side, way) < 0f ? side : -way);
        }
    }

    /// <summary>How a way over the ground went.</summary>
    internal readonly struct Stretch
    {
        public Stretch(Vector3 place, Footing ground, float share, Vector3 side = default, Entity entity = null)
        {
            Place = place;
            Ground = ground;
            Share = share;
            Side = side;
            Entity = entity;
        }

        /// <summary>Where he has come to.</summary>
        public Vector3 Place { get; }

        /// <summary>What he stands on there; nothing when he is over an edge.</summary>
        public Footing Ground { get; }

        /// <summary>How much of the way he went, from 0 to 1.</summary>
        public float Share { get; }

        /// <summary>The level way that what stopped him faces, of length 1; nothing if nothing did.</summary>
        public Vector3 Side { get; }

        /// <summary>Who stopped him; null for the map and for nothing.</summary>
        public Entity Entity { get; }

        public bool IsStopped => Side != Vector3.Zero;
    }
}

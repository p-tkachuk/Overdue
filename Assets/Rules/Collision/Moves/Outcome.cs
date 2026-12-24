using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>
    /// What has come of a move so far. The entities are to be added from the highest number to the lowest, and the map
    /// last: of those that stop it at nearly the same place the last one is named.
    /// </summary>
    internal struct Outcome
    {
        // As near to each other along the way are stops that count as the same.
        private const double SAME_PLACE = 0.01;

        // The greatest share that is less than all of the way.
        private const float NEARLY_ALL = 0.99999994f;

        // The part of the way that SAME_PLACE is.
        private readonly double sameTime;

        // When it is stopped, and when it would be by what is named, which may be a little later.
        private double time;
        private double timeOfNamed;

        private Entity entity;
        private Matter matter;
        private string picture;
        private Vector3 normal;
        private float distance;

        private bool beginsInMap;
        private Entity beginsIn;
        private bool staysInside;

        public Outcome(in Path path) : this()
        {
            double length = Math.Sqrt(Vector3d.Dot(path.Way, path.Way));
            sameTime = length > 0 ? SAME_PLACE / length : 0;
            time = timeOfNamed = double.PositiveInfinity;
        }

        /// <summary>What comes later on the way than this does not matter any more.</summary>
        public double Until => Math.Min(1, time + sameTime);

        /// <summary>All that the solids are in which it begins.</summary>
        public Matter MatterAtStart { get; private set; }

        /// <summary>Adds a solid that the move begins in.</summary>
        /// <param name="owner">Null for the map.</param>
        public void AddBeginning(Entity owner, Matter solid, bool endsInside)
        {
            MatterAtStart |= solid;
            staysInside |= endsInside;
            if (owner == null)
            {
                beginsInMap = true;
            }
            else
            {
                beginsIn = owner;
            }
        }

        /// <summary>
        /// Adds a solid that stops the move, and says whether it is the one to be named now: then
        /// <see cref="Name"/> has to follow.
        /// </summary>
        public bool AddStop(Entity owner, double stop)
        {
            bool isNamed = stop < timeOfNamed || (owner != entity && stop <= time + sameTime);
            time = Math.Min(time, stop);
            return isNamed;
        }

        /// <summary>Names what stops the move.</summary>
        /// <param name="side">The side that it meets, as it stands in the level.</param>
        public void Name(Entity owner, double stop, Matter solid, in FlatSide side, string sidePicture)
        {
            timeOfNamed = stop;
            entity = owner;
            matter = solid;
            normal = side.Normal.ToSingle();
            distance = (float)side.Distance;
            picture = sidePicture;
        }

        public Meeting ToMeeting(in Path path, Vector3 to)
        {
            bool isStopped = time <= 1;
            return new Meeting(
                isStopped ? Math.Min((float)time, NEARLY_ALL) : 1,
                isStopped ? (path.From + path.Way * time).ToSingle() : to,
                normal, distance, entity, matter, picture, beginsInMap, beginsIn, staysInside);
        }
    }
}

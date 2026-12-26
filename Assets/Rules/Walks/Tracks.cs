using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>The ways behind all who are followed, for as long as somebody follows them.</summary>
    internal sealed class Tracks
    {
        // A new one goes over the ground as far as this above and below the place before.
        private const float STEP = 16f;

        // Where there is no room it turns by so many degrees.
        private const float TURN = 22.5f;
        private const float HALF_TURN = 180f;
        private const float FULL_TURN = 360f;

        private readonly Level level;
        private readonly Footing footing;
        private readonly Dictionary<Entity, Track> tracks = new Dictionary<Entity, Track>();

        // By whom they follow, also before there is a way behind that one. Some may follow somebody else by now.
        private readonly Dictionary<Entity, HashSet<Entity>> followers = new Dictionary<Entity, HashSet<Entity>>();

        public Tracks(Level level, Footing footing)
        {
            this.level = level;
            this.footing = footing;
        }

        /// <summary>Takes in where all are now, and forgets the ways of those whom nobody follows any more.</summary>
        public void Note()
        {
            if (followers.Count == 0)
            {
                return;
            }

            foreach (Entity whom in followers.Keys.ToList())
            {
                ForgetUnlessFollowed(whom);
            }

            foreach (KeyValuePair<Entity, Track> track in tracks)
            {
                track.Value.Note(track.Key.Place);
            }
        }

        /// <summary>The way behind somebody, for one who follows him. When there is none yet it is laid.</summary>
        public Track Behind(Entity whom, Entity follower)
        {
            Join(follower, whom);
            if (!tracks.TryGetValue(whom, out Track track))
            {
                track = new Track(Lay(whom).Reverse());
                tracks.Add(whom, track);
            }

            track.Note(whom.Place);
            return track;
        }

        /// <summary>Somebody begins to follow somebody. A way that is not there yet is laid later.</summary>
        public void Join(Entity follower, Entity whom)
        {
            if (!followers.TryGetValue(whom, out HashSet<Entity> all))
            {
                all = new HashSet<Entity>();
                followers.Add(whom, all);
            }

            all.Add(follower);
        }

        /// <summary>
        /// Takes the way behind one as that behind another, whom somebody follows or is about to. Who follows that one
        /// goes on along it.
        /// </summary>
        public void Copy(Entity from, Entity to)
        {
            if (tracks.TryGetValue(from, out Track track))
            {
                tracks[to] = track.Copy();
            }
        }

        /// <summary>Forgets the way behind somebody, unless somebody in the level follows him.</summary>
        public void ForgetUnlessFollowed(Entity whom)
        {
            if (followers.TryGetValue(whom, out HashSet<Entity> all))
            {
                all.RemoveWhere(one => one.Walk?.Follows != whom || level.Find(one.Number) != one);
                if (all.Count == 0 || level.Find(whom.Number) != whom)
                {
                    followers.Remove(whom);
                    tracks.Remove(whom);
                }
            }
        }

        // Straight back from the way he faces, as far as there is room. The nearest place comes first.
        private Vector3[] Lay(Entity whom)
        {
            Obstacles obstacles = Barriers.ForPushed(whom);
            var places = new Vector3[Track.LENGTH];
            Vector3 place = whom.Place;
            float yaw = whom.Angles.Y + HALF_TURN;
            for (int index = 0; index < places.Length; index++)
            {
                bool hasRoom = false;
                for (float turned = 0f; turned < FULL_TURN && !hasRoom; turned += TURN)
                {
                    Vector3 next = place + new Vector3(Yaws.DirectionOf(yaw) * Track.APART, 0f);
                    hasRoom = footing.TryLower(whom, next, STEP, obstacles, out Vector3 ground);
                    if (hasRoom)
                    {
                        place = ground;
                    }
                    else
                    {
                        yaw += TURN;
                    }
                }

                places[index] = place;
            }

            return places;
        }
    }
}

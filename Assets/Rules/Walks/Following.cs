using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// Has people walk behind others, on the way that those have come. Meanwhile they are in nobody's way: who leads
    /// could not turn round otherwise.
    /// </summary>
    internal sealed class Following
    {
        // He goes at most so many times as fast as the one whom he follows.
        private const float FASTER = 1.1f;

        private readonly Level level;
        private readonly Notebook notebook;
        private readonly Tracks tracks;

        // The tick in which the ways of all were taken in last.
        private long noted;

        public Following(Level level, Notebook notebook, Footing footing)
        {
            this.level = level;
            this.notebook = notebook;
            tracks = new Tracks(level, footing);
            noted = level.Ticks;
            foreach (Entity entity in level.Entities)
            {
                if (entity.Walk?.Follows is Entity whom)
                {
                    entity.Stops = Stops.Nothing;
                    tracks.Join(entity, whom);
                }
            }
        }

        /// <summary>
        /// Has somebody follow somebody else. If that one follows him, that is over: he takes the way with him on which
        /// he has come behind him.
        /// </summary>
        public void Begin(Entity who, Entity whom, float distance)
        {
            if (whom != who && whom.Walk?.Follows == who)
            {
                tracks.Copy(who, whom);
                End(whom);
            }

            if (who.Walk.Follows != whom)
            {
                End(who);
            }

            who.Walk.Follows = whom;
            who.Walk.Distance = distance;
            who.Stops = Stops.Nothing;
            tracks.Join(who, whom);
            notebook.Of(who).IsToBePut = true;
        }

        /// <summary>He follows nobody any more. If he has followed somebody he is in the way of others again.</summary>
        public void End(Entity who)
        {
            Entity whom = who.Walk.Follows;
            who.Walk.Follows = null;
            who.Walk.Distance = 0f;
            if (whom != null)
            {
                who.Stops = Stops.Box;
                tracks.ForgetUnlessFollowed(whom);
            }
        }

        /// <summary>
        /// Takes in where all are who are followed. Asked for in every tick, also when nobody goes after them now.
        /// </summary>
        public void Note()
        {
            if (noted != level.Ticks)
            {
                noted = level.Ticks;
                tracks.Note();
            }
        }

        /// <summary>A tick of one who follows somebody.</summary>
        public void GoOn(Entity who)
        {
            Entity whom = who.Walk.Follows;
            if (whom == who || level.Find(whom.Number) != whom)
            {
                End(who);
                return;
            }

            Vector3 place = tracks.Behind(whom, who).Back(whom.Place, who.Walk.Distance);
            Notes notes = notebook.Of(who);
            if (notes.IsToBePut)
            {
                notes.IsToBePut = false;
                who.MoveTo(place, who.Angles);
            }
            else if (whom.Driver <= Driver.Walk)
            {
                GoTowards(who, place, Legs.LengthOf(whom.Velocity) * FASTER);
            }
        }

        // Straight, through whatever there is.
        private static void GoTowards(Entity who, Vector3 place, float most)
        {
            Vector3 way = place - who.Place;
            float length = way.Length();
            if (!(most > 0f) || !(length > 0f))
            {
                return;
            }

            Vector3 step = length > most ? way * (most / length) : way;
            Vector2 direction = Yaws.Between(who.Place, who.Place + step);
            float yaw = direction == Vector2.Zero ? who.Angles.Y : Yaws.Of(direction);
            who.MoveTo(who.Place + step, new Vector3(who.Angles.X, yaw, who.Angles.Z));
            who.Velocity = Legs.VelocityOf(Yaws.Ground(step));
            who.Animation.Clear();
        }
    }
}

using System;
using Overdue.Levels;

namespace Overdue.Animations
{
    /// <summary>
    /// Tells from the way that somebody is drawn what he does: whether he stands, walks, runs or falls.
    /// </summary>
    internal sealed class Bearing
    {
        // By how much of his gait he walks at least, and runs.
        private const double WALKING = 0.1;
        private const double RUNNING = 2;

        // Speeds come from rounded places. One who goes exactly as fast as a limit is always taken for faster.
        private const double ROUNDED = 0.999;

        // How far off a right angle his way has to be to go backwards, as a share of the way; for the same reason.
        private const double SIDEWAYS = 0.002;

        // Degrees a second, and how many of them have to come together: one who is turned a little at once, or to and
        // fro, stands, however short the frames are.
        private const double TURNING = 60;
        private const double TURNED = 3;

        // Units a second. Slower is only the rounding of a height.
        private const double FALLING = 0.01;

        private const double HALF_CIRCLE = 180;

        private readonly Entity entity;
        private readonly Ground ground;
        private readonly Cast cast;

        private Footing? footing;

        // How many degrees he has turned since he began to turn fast enough.
        private double turned;

        public Bearing(Entity entity, Ground ground, Cast cast)
        {
            this.entity = entity;
            this.ground = ground;
            this.cast = cast;
        }

        private Nature Nature => entity.Kind?.Nature ?? Nature.Thing;

        private bool IsOnFoot => Nature is Nature.Character or Nature.Member or Nature.Scavenger;

        /// <summary>
        /// How fast he walks, in units a second, which is also how far a round of it is; 0 for one who has no gait.
        /// </summary>
        public double Gait => entity.Kind.WalkSpeed * entity.Look.Scale.Y;

        /// <summary>What he does in the first frame, before it can be seen how he moves.</summary>
        /// <param name="isNew">Whether he did not do before what he was asked for.</param>
        public Line Begin(bool isNew)
        {
            turned = 0;
            if ((IsOnFoot || Nature == Nature.Flyer) && !(Gait > 0))
            {
                return Line.Gliding;
            }

            return isNew ? Line.Standing : Line.Unknown;
        }

        /// <summary>What he does in a frame.</summary>
        /// <param name="way">How far he has gone in it over what he stands on, in units.</param>
        /// <param name="round">For one who walks or runs, how far a round of that is; else 0.</param>
        public Line Read(Track track, double seconds, out double way, out double round)
        {
            double x = track.AlongX;
            double y = track.AlongY;
            way = Length(x, y);
            round = 0;
            bool isTurning = FollowTurn(track.Turn, seconds);
            bool isOnFoot = IsOnFoot;
            if (!isOnFoot && Nature != Nature.Flyer)
            {
                return ReadInAir(track, seconds);
            }

            double gait = Gait;
            if (!(gait > 0))
            {
                return IsBackwards(x, y, way, track.Yaw) ? Line.GlidingBackwards : Line.Gliding;
            }

            if (isOnFoot)
            {
                Footing now = ground.Find(entity, footing);
                footing = now;
                if (!now.IsOnGround)
                {
                    return ReadInAir(track, seconds);
                }

                Track carrier = now.Carrier == null ? null : cast.TrackOf(now.Carrier);
                if (carrier != null)
                {
                    x -= carrier.AlongX;
                    y -= carrier.AlongY;
                    way = Length(x, y);
                }
            }

            double speed = way / seconds;
            if (speed < WALKING * gait * ROUNDED)
            {
                return isTurning ? Line.Turning : Line.Standing;
            }

            double run = entity.Kind.RunSpeed * entity.Look.Scale.Y;
            if (run > 0 && speed >= RUNNING * gait * ROUNDED)
            {
                round = run;
                return Line.Running;
            }

            round = gait;
            return IsBackwards(x, y, way, track.Yaw) ? Line.Backwards : Line.Forwards;
        }

        private static Line ReadInAir(Track track, double seconds) =>
            Math.Abs(track.Rise) > FALLING * seconds ? Line.Falling : Line.Drifting;

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        private static bool IsBackwards(double x, double y, double way, double yaw)
        {
            if (way == 0)
            {
                return false;
            }

            double angle = yaw * Math.PI / HALF_CIRCLE;
            return x * Math.Cos(angle) + y * Math.Sin(angle) < -SIDEWAYS * way;
        }

        private bool FollowTurn(double turn, double seconds)
        {
            turned = Math.Abs(turn) >= TURNING * seconds * ROUNDED ? turned + turn : 0;
            return Math.Abs(turned) >= TURNED * ROUNDED;
        }
    }
}

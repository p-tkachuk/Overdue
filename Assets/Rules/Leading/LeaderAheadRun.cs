using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>Finds what is before the view in one level, and chooses it when the player says so.</summary>
    internal sealed class LeaderAheadRun : ILeaderAheadRun
    {
        /// <summary>The variable that takes the pointer away while it is 1.</summary>
        public const string WITHOUT_POINTER = "forcecursormode";

        /// <summary>The variable that gives the pointer a trail.</summary>
        public const string WITH_TRAIL = "gl_cursortrail";

        private const string CLICK = "lmb";

        private readonly Level level;
        private readonly IMoversRun movers;
        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Views views;
        private readonly Pointer pointer;
        private readonly PointerFlight flight;
        private readonly IKeys keys;
        private readonly ISettings settings;
        private readonly IRequests requests;

        public LeaderAheadRun(
            Level level, IMoversRun movers, Clock clock, Holds holds, Views views, Pointer pointer,
            PointerFlight flight, IKeys keys, ISettings settings, IRequests requests)
        {
            this.level = level;
            this.movers = movers;
            this.clock = clock;
            this.holds = holds;
            this.views = views;
            this.pointer = pointer;
            this.flight = flight;
            this.keys = keys;
            this.settings = settings;
            this.requests = requests;
        }

        public bool IsForSkill { get; set; }

        public Entity PointedAt { get; private set; }

        private bool IsStill => clock.Seconds <= 0;

        // The one that is shown, whoever has it.
        private Eye Eye => views[holds.Of(Things.View)];

        private bool MayChoose => !IsStill && level.Leader != null && IsHis(Things.Keys) && IsHis(Things.Leader);

        public void Frame(bool isTurning)
        {
            if (isTurning || !IsHis(Things.Pointer) || level.Leader == null || settings.Number(WITHOUT_POINTER) == 1)
            {
                flight.Hide();
                return;
            }

            if (IsStill)
            {
                flight.Rest(pointer.Place.X);
                return;
            }

            Eye eye = Eye;
            SightLine line = SightLine.Through(eye, pointer.Place);
            Meeting met = line.Meet(level);
            PointedAt = met.Entity;
            var choice = new Choice(met.Entity, IsForSkill);
            bool isInReach = Reach.OfPointer(choice, met, level.Leader, IsForSkill);
            Under under = isInReach ? Under.InReach : choice.IsPossible ? Under.OutOfReach : Under.Nothing;
            flight.Float(line, met.Share, pointer.Place.X, eye.Angles, under, clock.Now);
            flight.Trail(settings.Number(WITH_TRAIL) != 0);

            // Last, as anything can come of it, even another level.
            if (isInReach && MayChoose && keys.Button(CLICK).WasPressed)
            {
                choice.Make(requests, movers, level.Leader);
            }
        }

        /// <summary>Chooses what is straight ahead of the view, with or without a pointer.</summary>
        public void ChooseAhead()
        {
            if (!MayChoose)
            {
                return;
            }

            Meeting met = SightLine.Ahead(Eye).Meet(level);
            var choice = new Choice(met.Entity, IsForSkill);
            bool isChosen = Reach.OfKey(choice, met);
            PointedAt = isChosen ? met.Entity : null;
            if (isChosen)
            {
                choice.Make(requests, movers, level.Leader);
            }
        }

        // Whether nobody has taken it from the player who walks about.
        private bool IsHis(Things thing) => holds.Of(thing) == Holder.Walking;
    }
}

using System;
using System.Numerics;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// From where a battle is seen. The view has a place that it goes to, its goal, and glides after it. The goal goes
    /// round on the cylinder by a yaw of its own, which goes after the one that is wanted.
    /// </summary>
    public sealed class BattleView : IBattleView
    {
        // Of the way that the angles still have to go, in each frame.
        private const double SHARE_OF_TURN = 0.2;

        private readonly Views views;
        private readonly Holds holds;
        private readonly ILens lens;

        // Stays from one battle to the next.
        private readonly ViewCourse course = new ViewCourse();

        // Null when none goes on. Then the rest means nothing.
        private Battle battle;
        private ViewNumbers numbers;
        private Vector3 middle;

        // Null for none.
        private Spot from;
        private Spot at;

        // What is shown.
        private Vector3 place;
        private Vector3 angles;

        // Whether a scene glides to where it stands, so that it must not move.
        private bool isAwaiting;

        public BattleView(Views views, Holds holds, ILens lens)
        {
            this.views = views;
            this.holds = holds;
            this.lens = lens;
        }

        private bool IsSceneSeen => holds.Of(Things.View) == Holder.Scene;

        public void Begin(Battle battle, in Eye from)
        {
            this.battle = battle;
            numbers = new ViewNumbers(battle.Layout.Arena);
            middle = battle.Layout.Arena.Place;
            this.from = null;
            at = null;
            place = from.Place;
            angles = from.Angles;
            isAwaiting = false;
        }

        public void LookFrom(Spot spot)
        {
            if (battle != null)
            {
                from = spot;
                numbers = new ViewNumbers(battle.Layout.Arena);
            }
        }

        public void LookAt(Spot spot, bool isHit = false)
        {
            if (battle == null)
            {
                return;
            }

            at = spot;
            if (isHit)
            {
                numbers = new ViewNumbers(battle.Layout.Arena).With(spot.Block);
            }
        }

        public void LetGo()
        {
            from = null;
            at = null;
        }

        public void AwaitGlide()
        {
            if (battle == null || !IsSceneSeen)
            {
                return;
            }

            LetGo();
            course.Want(YawOfScene());
            course.Arrive();
            place = FindGoal();
            angles = FindAngles(place);
            isAwaiting = true;
            Show();
        }

        public void Frame(float seconds)
        {
            if (battle == null || seconds == 0f)
            {
                return;
            }

            bool isSceneSeen = IsSceneSeen;
            isAwaiting &= isSceneSeen;
            if (isAwaiting)
            {
                return;
            }

            if (isSceneSeen)
            {
                course.Arrive();
                course.Want(YawOfScene());
            }
            else if (from != null)
            {
                course.Want(ViewAngles.YawOf(from.Place - middle) + numbers.YawBeside);
            }

            course.Go(Math.Min(seconds * numbers.Speed, 1.0));
            Vector3 goal = FindGoal();
            Vector3 wanted = FindAngles(goal);
            angles = isSceneSeen ? wanted : ViewAngles.Turn(angles, wanted, SHARE_OF_TURN);
            place = ViewWall.LeadOut(battle.Level, Vector3.Lerp(place, goal, numbers.ShareOfGlide));
            Show();
        }

        public void KeepWithin(float yaw, float width) => course.KeepWithin(yaw, width);

        public void Move(Vector3 way) => middle += way;

        public void End()
        {
            battle = null;
            LetGo();
        }

        private double YawOfScene() => ViewAngles.YawOf(views[Holder.Scene].Place - middle);

        private Vector3 FindGoal() =>
            middle + ViewAngles.Along(course.Yaw) * numbers.FromMiddle + Vector3.UnitZ * numbers.OverMiddle;

        private Vector3 FindAngles(Vector3 goal)
        {
            Vector3 target = at?.Place ?? middle - Vector3.UnitZ * numbers.IdleDepth;
            return ViewAngles.Of(target - goal);
        }

        private void Show() => views[Holder.Battle] = new Eye(place, angles, lens.Angle);
    }
}

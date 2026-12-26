using System.Numerics;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Talks
{
    /// <summary>
    /// The view of a talk in one level: whether it has the view, for how long, and between which two ends. How it gets
    /// there <see cref="ViewGlide"/> knows.
    /// </summary>
    internal sealed class TalkViewRun : ITalkViewRun
    {
        // For the angle of a window that does not have it at once.
        private const float SECONDS_OF_ANGLE = 1f;

        private readonly ViewProgram program;
        private readonly Level level;
        private readonly ILeaderViewRun walking;
        private readonly ILeaderAheadRun ahead;
        private readonly ViewWindows windows;
        private readonly ViewNumbers numbers = new ViewNumbers();
        private readonly ViewStand stand;
        private readonly ViewGlide glide;
        private readonly ViewWish wish;

        // Both are missing as long as it does not have the view.
        private readonly ViewEnds ends;

        // Whether it had the view as the last frame ended.
        private bool hadView;

        // How often it is told to give the view back and does not.
        private int stays;

        private bool isLeft;

        /// <param name="walking">The walking view of the same level.</param>
        /// <param name="ahead">Knows whom the player has chosen.</param>
        /// <param name="windows">Fill in what a window leaves out.</param>
        public TalkViewRun(
            ViewProgram program, Level level, ILeaderViewRun walking, ILeaderAheadRun ahead, ViewWindows windows)
        {
            this.program = program;
            this.level = level;
            this.walking = walking;
            this.ahead = ahead;
            this.windows = windows;
            var box = new ViewBox(level);
            stand = new ViewStand(level, program.Clock, box);
            glide = new ViewGlide(new ViewWay(box));
            wish = new ViewWish(level, program.Pointer);
            ends = new ViewEnds(level);
            Names = new ViewNames(level);
        }

        public bool HasView { get; private set; }

        /// <summary>Whether a battle has the view. Then this one does not come.</summary>
        public bool IsInBattle => program.Holds.Of(Things.View) == Holder.Battle;

        /// <summary>Know who is meant by what a line says.</summary>
        public ViewNames Names { get; }

        // A scene that plays holds the leader.
        private bool IsInScene => program.Holds.Of(Things.Leader) == Holder.Scene;

        private bool IsLeaderFree => program.Holds.Of(Things.Leader) == Holder.Walking;

        /// <inheritdoc/>
        public void Frame()
        {
            if (isLeft)
            {
                return;
            }

            wish.BeginFrame();
            if (HasView && IsInBattle)
            {
                LetGo();
            }

            if (HasView && program.Clock.Seconds > 0f)
            {
                Step();
            }

            hadView = HasView;
        }

        /// <summary>The level is left. What is asked after that does nothing.</summary>
        public void Leave()
        {
            LetGo();
            isLeft = true;
        }

        /// <summary>
        /// Takes the view, if it does not have it and no battle does. It can be given back at once, when the player
        /// walks.
        /// </summary>
        public void Take()
        {
            if (HasView || IsInBattle)
            {
                return;
            }

            if (!hadView && level.Leader != null && program.Holds.Of(Things.View) == Holder.Walking)
            {
                // He has not been turned by who walks him while he stood.
                level.Leader.StepTo(level.Leader.Place, new Vector3(0f, walking.Yaw, 0f));
            }

            walking.IsFromHisEyes = false;
            HasView = true;
            program.Holds.Take(Holder.Talk, Things.View);
            Eye eye = program.Views[Holder.Walking];
            glide.Begin(eye.Place, eye.Angles);
            numbers.Reset();
            stays = 0;
            wish.ForgetPushes();
            Show();
            Step();
        }

        /// <summary>
        /// Gives the view back, if it has it, and has the walking view take over in the same moment, so that whoever
        /// takes the view next begins from there.
        /// </summary>
        public void GiveBack()
        {
            if (!HasView)
            {
                return;
            }

            LetGo();
            if (IsInBattle)
            {
                return;
            }

            if (IsLeaderFree)
            {
                walking.Frame(isLed: false);
            }
            else
            {
                walking.Zip();
            }
        }

        /// <summary>A window closes, or a line says the same: gives the view back, unless it is to stay.</summary>
        public void Restore()
        {
            if (HasView && stays > 0)
            {
                stays--;
            }
            else
            {
                GiveBack();
            }
        }

        /// <summary>Gives the view back, and has the player see through the leader's eyes or from behind him.</summary>
        public void GiveBackTo(bool hisEyes)
        {
            GiveBack();
            walking.IsFromHisEyes = hisEyes;
        }

        /// <summary>
        /// Sets one of its ends, and takes the view for that. A missing one takes the end away, and without any the
        /// view is given back.
        /// </summary>
        public void Set(ViewSide side, in ViewEnd end)
        {
            if (IsInBattle)
            {
                return;
            }

            ends.Set(side, end);
            if (!end.IsMissing)
            {
                Take();
            }
            else if (ends.AreBothMissing)
            {
                GiveBack();
            }
        }

        /// <summary>Sets one of its numbers, as a line names it.</summary>
        public void Set(string name, double value)
        {
            if (HasView)
            {
                numbers.Set(name, value);
            }
        }

        /// <summary>
        /// Goes at once to where it would glide. Without the view it is the walking view that does so, unless a battle
        /// has the view.
        /// </summary>
        public void Zip()
        {
            if (HasView)
            {
                Arrive();
            }
            else if (!IsInBattle)
            {
                walking.Zip();
            }
        }

        /// <summary>A window opens that wants a view of its own.</summary>
        /// <param name="talk">Null when nobody talks in it.</param>
        public void Look(WindowTalk talk, WindowView view)
        {
            WindowView wanted = windows.Complete(talk, view, ahead.PointedAt);
            bool isAtOnce = wanted.IsAtOnce != null;
            if (!IsInScene && !IsInBattle)
            {
                Take();
                numbers.Take(wanted);
                SetIfNamed(ViewSide.From, wanted.From);
                SetIfNamed(ViewSide.To, wanted.To);
                if (isAtOnce)
                {
                    Arrive();
                }

                stays = wanted.Restores switch
                {
                    null => 1,
                    1 => 0,
                    _ => stays,
                };
            }

            if (wanted.Angle is int angle)
            {
                program.Lens.Set(angle, isAtOnce ? 0f : SECONDS_OF_ANGLE);
            }
        }

        private void SetIfNamed(ViewSide side, string text)
        {
            if (!string.IsNullOrEmpty(text) && Names.TryFind(text, out ViewEnd end))
            {
                Set(side, end);
            }
        }

        // One step, and then the rest of the way at once.
        private void Arrive()
        {
            if (HasView && Step())
            {
                glide.Arrive();
                Show();
            }
        }

        // Whether it came to its end. If not, it stands where it stood.
        private bool Step()
        {
            if (IsInScene)
            {
                return false;
            }

            if (ends.LoseLast() || (stays == 0 && IsLeaderFree && wish.IsThere()))
            {
                // The walking view's own frame comes right after.
                LetGo();
                return false;
            }

            bool isDone = level.Leader != null || !ends.IsOneMissing;
            if (isDone)
            {
                Vector3 point = stand.PointOf(ends.To, numbers);
                glide.Step(stand.PlaceFor(ends.From, point, numbers), point, numbers);
            }

            Show();
            return isDone;
        }

        private void LetGo()
        {
            HasView = false;
            ends.Clear();
            program.Holds.LetGo(Holder.Talk, Things.View);
        }

        private void Show() =>
            program.Views[Holder.Talk] = new Eye(glide.Place, glide.Angles, program.Lens.Angle);
    }
}

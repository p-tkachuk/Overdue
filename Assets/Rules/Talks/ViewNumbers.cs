using Overdue.Dialogs;

namespace Overdue.Talks
{
    /// <summary>The numbers that a view of a talk goes by, which windows and lines change.</summary>
    internal sealed class ViewNumbers
    {
        // In front of the name of a number a line has four letters more, such as "cam_".
        private const int BEFORE_NAME = 4;

        // Those with which it begins. The others are 0 then.
        private const float FIRST_PITCH = -45f;
        private const float FIRST_DISTANCE = 64f;
        private const float FIRST_SPEED = 400f;
        private const float FIRST_LAG = 400f;
        private const float FIRST_LIFT = 72f;

        public ViewNumbers()
        {
            Reset();
        }

        /// <summary>Degrees that it stands further round the one it is seen from.</summary>
        public float Yaw { get; private set; }

        /// <summary>The direction from that one up to the view: below 0 it stands above him.</summary>
        public float Pitch { get; private set; }

        /// <summary>How far from him it stands.</summary>
        public float Distance { get; private set; }

        /// <summary>How far before the leader it looks when it looks at nobody.</summary>
        public float Ahead { get; private set; }

        /// <summary>The highest speed, in units for a certain number of frames, see <see cref="ViewGlide"/>.</summary>
        public float Speed { get; private set; }

        /// <summary>How closely it follows: the higher, the faster it goes and turns.</summary>
        public float Lag { get; private set; }

        /// <summary>How far over somebody's place it looks.</summary>
        public float Lift { get; private set; }

        /// <summary>Whether people and things can be in its way too.</summary>
        public bool IsStoppedByPeople { get; private set; }

        /// <summary>Those with which it begins each time that it takes the view.</summary>
        public void Reset()
        {
            Yaw = 0f;
            Pitch = FIRST_PITCH;
            Distance = FIRST_DISTANCE;
            Ahead = 0f;
            Speed = FIRST_SPEED;
            Lag = FIRST_LAG;
            Lift = FIRST_LIFT;
            IsStoppedByPeople = false;
        }

        /// <summary>Takes over those that a window has. The others stay.</summary>
        public void Take(WindowView view)
        {
            Yaw = Of(view.Yaw, Yaw);
            Pitch = Of(view.Pitch, Pitch);
            Distance = Of(view.Distance, Distance);
            Ahead = Of(view.Ahead, Ahead);
            Speed = Of(view.Speed, Speed);
            Lag = Of(view.Lag, Lag);
            Lift = Of(view.Lift, Lift);
            IsStoppedByPeople = view.KeepsClear is int keepsClear ? keepsClear == 0 : IsStoppedByPeople;
        }

        /// <summary>Sets one of them, as a line names it. With another name nothing happens.</summary>
        /// <param name="name">In any case, with the letters before it, whatever they are.</param>
        public void Set(string name, double value)
        {
            if (name.Length <= BEFORE_NAME)
            {
                return;
            }

            float number = ViewMath.Usable(value);
            switch (name.Substring(BEFORE_NAME).ToLowerInvariant())
            {
                case "yaw":
                    Yaw = number;
                    break;
                case "pitch":
                    Pitch = number;
                    break;
                case "fardist":
                    Distance = number;
                    break;
                case "fwddist":
                    Ahead = number;
                    break;
                case "movespeed":
                    Speed = number;
                    break;
                case "lagfactor":
                    Lag = number;
                    break;
                case "lift":
                    Lift = number;
                    break;
            }
        }

        private static float Of(int? number, float before) => number is int known ? ViewMath.Usable(known) : before;
    }
}

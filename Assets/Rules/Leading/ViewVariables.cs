using System.Numerics;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Leading
{
    /// <summary>The console's variables that the view goes by. They are read whenever they are asked for.</summary>
    internal sealed class ViewVariables
    {
        private const string SENSITIVITY = "sensitivity";
        private const string TURN = "m_yaw";
        private const string TILT = "m_pitch";
        private const string DISTANCE = "cam_fardist";
        private const string LIFT = "cam_lift";
        private const string LAG = "cam_lagfactor";
        private const string OUTER_ASIDE = "cam_oh";
        private const string INNER_ASIDE = "cam_ih";
        private const string OUTER_UPRIGHT = "cam_ov";
        private const string INNER_UPRIGHT = "cam_iv";

        // The picture that the pointer moves on, and the last places on it.
        private const float HALF_WIDTH = 320f;
        private const float HALF_HEIGHT = 240f;
        private const float LAST_ACROSS = 639f;
        private const float LAST_DOWN = 479f;

        private const float HUNDREDTH = 0.01f;

        private readonly ISettings settings;

        public ViewVariables(ISettings settings)
        {
            this.settings = settings;
            settings.Add(SENSITIVITY, "2");
            settings.Add(TURN, "0.05");
            settings.Add(TILT, "0.05");
            settings.Add(DISTANCE, "64");
            settings.Add(LIFT, "72");
            settings.Add(LAG, "5");
            settings.Add(OUTER_ASIDE, "50");
            settings.Add(OUTER_UPRIGHT, "50");
            settings.Add(INNER_ASIDE, "90");
            settings.Add(INNER_UPRIGHT, "90");
        }

        /// <summary>How far behind him the view is.</summary>
        public float Distance => settings.Number(DISTANCE);

        /// <summary>How high over his place the point is that is looked at.</summary>
        public float Lift => settings.Number(LIFT);

        /// <summary>How much the view trails; 0 for not at all.</summary>
        public float Lag => settings.Number(LAG);

        /// <summary>Turns a look by all that the mouse moves.</summary>
        public Gaze Turn(Gaze look, Vector2 step)
        {
            float sensitivity = settings.Number(SENSITIVITY);
            return look.Turned(
                step.Y * sensitivity * settings.Number(TILT), -step.X * sensitivity * settings.Number(TURN));
        }

        /// <summary>
        /// Turns a look by what the mouse moves towards a side of the picture that the pointer is near to.
        /// </summary>
        public Gaze TurnAtSides(Gaze look, Pointer pointer)
        {
            Vector2 step = pointer.Step;
            Vector2 place = pointer.Place;
            float across = NearSide(step.X, place.X, LAST_ACROSS, HALF_WIDTH, OUTER_ASIDE, INNER_ASIDE);
            float down = NearSide(step.Y, place.Y, LAST_DOWN, HALF_HEIGHT, OUTER_UPRIGHT, INNER_UPRIGHT);
            return Turn(look, new Vector2(step.X * across, step.Y * down));
        }

        // How much of a movement counts, from 0 to 1, by how far the pointer is from the side that it goes to.
        private float NearSide(float step, float place, float last, float half, string outer, string inner)
        {
            float distance = step > 0f ? last - place : place;
            float full = settings.Number(outer) * HUNDREDTH * half;
            float none = settings.Number(inner) * HUNDREDTH * half;
            if (distance <= full)
            {
                return 1f;
            }

            return distance >= none ? 0f : (none - distance) / (none - full);
        }
    }
}

using System;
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
        private const string AHEAD = "cam_fwddist";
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

        // Whoever goes so far from one tick to the next can turn the view from anywhere on the picture.
        private const float WHOLE_PICTURE = 40f;

        private readonly ISettings settings;

        public ViewVariables(ISettings settings)
        {
            this.settings = settings;
            settings.Add(SENSITIVITY, "2");
            settings.Add(TURN, "0.05");
            settings.Add(TILT, "0.05");
            settings.Add(DISTANCE, "64");
            settings.Add(AHEAD, "0");
            settings.Add(LIFT, "72");
            settings.Add(LAG, "5");
            settings.Add(OUTER_ASIDE, "50");
            settings.Add(OUTER_UPRIGHT, "50");
            settings.Add(INNER_ASIDE, "90");
            settings.Add(INNER_UPRIGHT, "90");
        }

        /// <summary>How far behind him the view is.</summary>
        public float Distance => settings.Number(DISTANCE);

        /// <summary>
        /// How far before him the point is that is looked at. The view is as much further from that point.
        /// </summary>
        public float Ahead => settings.Number(AHEAD);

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
        /// Turns a look by what the mouse moves towards a side of the picture that the pointer is near to. What is near
        /// reaches the further into the picture the faster he goes.
        /// </summary>
        /// <param name="gone">How far he has come since the last tick began.</param>
        public Gaze TurnAtSides(Gaze look, Pointer pointer, float gone)
        {
            Vector2 step = pointer.Step;
            Vector2 place = pointer.Place;
            float widening = MathF.Min(1f, gone / WHOLE_PICTURE);
            float across = NearSide(
                step.X, place.X, LAST_ACROSS, Reach(OUTER_ASIDE, HALF_WIDTH, LAST_ACROSS, widening),
                Reach(INNER_ASIDE, HALF_WIDTH, LAST_ACROSS, widening));
            float down = NearSide(
                step.Y, place.Y, LAST_DOWN, Reach(OUTER_UPRIGHT, HALF_HEIGHT, LAST_DOWN, widening),
                Reach(INNER_UPRIGHT, HALF_HEIGHT, LAST_DOWN, widening));
            return Turn(look, new Vector2(step.X * across, step.Y * down));
        }

        // How far from a side the variable reaches, which counts in hundredths of half the picture, and from there a
        // share of the way to the other side.
        private float Reach(string variable, float half, float last, float widening)
        {
            float reach = settings.Number(variable) * HUNDREDTH * half;
            return reach + (last - reach) * widening;
        }

        // How much of a movement counts, from 0 to 1, by how far the pointer is from the side that it goes to: all of it
        // up to the one distance, and nothing from the other on.
        private static float NearSide(float step, float place, float last, float full, float none)
        {
            float distance = step > 0f ? last - place : place;
            if (distance <= full)
            {
                return 1f;
            }

            return distance >= none ? 0f : (none - distance) / (none - full);
        }
    }
}

using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Tools.Flying
{
    /// <summary>An eye that flies through a level and through its walls, in map space.</summary>
    internal sealed class Flight
    {
        private const float STEEPEST = 89f;
        private const float FULL_TURN = 360f;
        private const float DEGREE = MathF.PI / 180f;

        private float yaw;
        private float pitch;

        public Flight(Vector3 place, float yaw)
        {
            Place = place;
            this.yaw = yaw;
        }

        /// <summary>Begins where an eye looks from, and looks the same way.</summary>
        public Flight(Eye eye)
            : this(eye.Place, eye.Angles.Y)
        {
            Turn(0f, -eye.Angles.X);
        }

        public Vector3 Place { get; private set; }

        /// <summary>Turns by degrees to the right and up. It never goes over straight up or down.</summary>
        public void Turn(float right, float up)
        {
            yaw = (yaw - right) % FULL_TURN;
            pitch = Math.Clamp(pitch - up, -STEEPEST, STEEPEST);
        }

        /// <summary>Goes so many units; which way is told by three shares, of which only their proportion counts.</summary>
        /// <param name="ahead">Along the view, up and down with it.</param>
        /// <param name="up">Straight up, however the view is pitched.</param>
        public void Move(float ahead, float right, float up, float units)
        {
            (float sin, float cos) = (MathF.Sin(yaw * DEGREE), MathF.Cos(yaw * DEGREE));
            (float down, float level) = (MathF.Sin(pitch * DEGREE), MathF.Cos(pitch * DEGREE));
            Vector3 way = (ahead * new Vector3(cos * level, sin * level, -down))
                + (right * new Vector3(sin, -cos, 0f)) + (up * Vector3.UnitZ);
            if (way != Vector3.Zero)
            {
                Place += Vector3.Normalize(way) * units;
            }
        }

        public Eye ToEye(float fieldOfView) => new Eye(Place, new Vector3(pitch, yaw, 0f), fieldOfView);
    }
}

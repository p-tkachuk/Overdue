using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>A shaking of the view, which stirs up the water too.</summary>
    internal sealed class Quake : IQuake
    {
        private readonly StirredWater water = new StirredWater();

        /// <summary>The most each angle is off.</summary>
        private Vector3 mostTurn;

        /// <summary>The most the place is off along the camera's directions, which are those at the start.</summary>
        private Vector3 mostAlong;
        private Vector3 forward;
        private Vector3 right;
        private Vector3 up;

        public bool IsShaking { get; private set; }

        public Vector3 Turn { get; private set; }

        public Vector3 Shift { get; private set; }

        public float Swell => water.Swell;

        public void Start(Vector3 turn, Vector3 along, Vector3 cameraAngles)
        {
            if (turn == Vector3.Zero && along == Vector3.Zero)
            {
                Stop();
                water.Calm();
                return;
            }

            IsShaking = true;
            mostTurn = turn;
            mostAlong = along;
            Directions.AxesOf(cameraAngles, out forward, out right, out up);
        }

        public void Stop()
        {
            IsShaking = false;
            Turn = Vector3.Zero;
            Shift = Vector3.Zero;
        }

        public void Step(float seconds, Func<float> random)
        {
            if (!IsShaking)
            {
                water.Step(seconds);
                return;
            }

            Turn = RandomSpread.Within(mostTurn, random);
            Vector3 along = RandomSpread.Within(mostAlong, random);
            Shift = forward * along.X + right * along.Y + up * along.Z;
            water.Stir();
        }

        public void StillWater() => water.Still();
    }
}

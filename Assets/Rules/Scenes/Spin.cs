using System.Numerics;
using Overdue.Cutscenes;

namespace Overdue.Scenes
{
    /// <summary>A turning that goes on by itself and is added to the angles that a script gives.</summary>
    internal sealed class Spin
    {
        private const float FULL_TURN = 360f;

        // Both in degrees a tick. A speed can grow for many minutes, and without its full turns it stays exact.
        private Vector3 speed;
        private Vector3 change;

        /// <summary>How far it has turned so far, less all full turns.</summary>
        public Vector3 Turn { get; private set; }

        /// <param name="degrees">In a second.</param>
        public void SetSpeed(Vector3 degrees) => speed = WithoutFullTurns(degrees * CutsceneLimits.TICK);

        /// <param name="degrees">By how much the speed in a second changes in each tick.</param>
        public void SetChange(Vector3 degrees) => change = WithoutFullTurns(degrees * CutsceneLimits.TICK);

        public void Tick()
        {
            speed = WithoutFullTurns(speed + change);
            Turn = WithoutFullTurns(Turn + speed);
        }

        /// <summary>Ends it. What it has turned is gone too.</summary>
        public void Clear() => speed = change = Turn = Vector3.Zero;

        private static Vector3 WithoutFullTurns(Vector3 angles) =>
            new Vector3(angles.X % FULL_TURN, angles.Y % FULL_TURN, angles.Z % FULL_TURN);
    }
}

using System;

namespace Overdue.Leading
{
    /// <summary>
    /// How far he is drawn turned away from where the player looks. It comes round to the way he goes, fast at first
    /// and then slower.
    /// </summary>
    internal sealed class Facing
    {
        // The share of what is left of a turn that is done in a second, as it begins.
        private const float QUICKNESS = 10f;

        private const float FULL_CIRCLE = 360f;

        private float turn;

        /// <summary>He faces where the player looks, once he goes.</summary>
        public void Reset() => turn = 0f;

        /// <summary>Turns him on for a frame, the shorter way round.</summary>
        /// <param name="wanted">The turn of the way he goes, in degrees.</param>
        /// <returns>The turn he has now.</returns>
        public float TurnTo(float wanted, float seconds)
        {
            float left = MathF.IEEERemainder(wanted - turn, FULL_CIRCLE);
            turn = MathF.IEEERemainder(turn + left * MathF.Min(1f, QUICKNESS * seconds), FULL_CIRCLE);
            return turn;
        }
    }
}

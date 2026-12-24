using System;
using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>
    /// A layer that drifts at a steady speed and bends to the left and right without an aim. How sharply it bends is
    /// the sine of an angle, its swing, so it is never more than the most, six tenths of that on average, and changes
    /// smoothly. The swing goes on evenly for a while, and then at another speed, at moments that chance gives.
    /// </summary>
    internal sealed class WanderingDrift : LayerDrift
    {
        private const double FULL_TURN = 2 * Math.PI;

        // 65 degrees a second.
        private const double SHARPEST_TURN = 65 * Math.PI / 180;

        // How often the swing changes its speed at the highest rate, and how far it goes at most between two changes on
        // average. Both were found by trying: with them a layer gets as far from its first direction as it should.
        private const double CHANGES_A_SECOND = 3.8;
        private const double WIDEST_SWING = 3;

        // It is moved in steps that are too short to be seen as corners, however long a frame of the program takes.
        private const double LONGEST_STEP = 1.0 / 60.0;

        private readonly Dice dice;
        private readonly double speed;
        private readonly double sharpness;
        private readonly double changesASecond;

        private double direction;
        private double swing;
        private double swingSpeed;
        private double untilChange = double.PositiveInfinity;

        /// <param name="speed">Widths and heights of the layer a second.</param>
        /// <param name="strength">How sharply it turns, from 0 to 1.</param>
        /// <param name="rate">How often that changes, from 0 for never to 1.</param>
        public WanderingDrift(Dice dice, double speed, double strength, double rate)
        {
            this.dice = dice;
            this.speed = speed;
            sharpness = SHARPEST_TURN * strength;

            // The way from the first direction is to grow as the rate gets lower, which it does with the root of this.
            changesASecond = CHANGES_A_SECOND * rate * rate;
            direction = dice.Share() * FULL_TURN;
            swing = dice.Share() * FULL_TURN;
            if (changesASecond > 0)
            {
                Change();
            }
        }

        public override void Move(double seconds)
        {
            while (seconds > 0)
            {
                double step = Math.Min(Math.Min(seconds, LONGEST_STEP), untilChange);

                // What counts for a step is how things are in its middle, so its length makes no difference.
                double turn = sharpness * Math.Sin(swing + swingSpeed * step / 2) * step;
                double middle = direction + turn / 2;
                Shift(speed * Math.Cos(middle) * step, speed * Math.Sin(middle) * step);
                direction += turn;
                swing += swingSpeed * step;
                seconds -= step;
                untilChange -= step;
                if (untilChange <= 0)
                {
                    Change();
                }
            }
        }

        // The next change is as likely at any moment as at any other.
        private void Change()
        {
            untilChange = -Math.Log(1 - dice.Share()) / changesASecond;
            swingSpeed = (2 * dice.Share() - 1) * WIDEST_SWING * changesASecond;
        }
    }
}

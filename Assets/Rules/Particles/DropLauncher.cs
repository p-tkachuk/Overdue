using System;
using System.Numerics;
using Overdue.Chance;

namespace Overdue.Particles
{
    /// <summary>Lets the particles of a spray begin: where, which way and how fast.</summary>
    internal sealed class DropLauncher
    {
        private const float FULL_TURN = 2f * MathF.PI;
        private const int QUARTERS = 4;

        // How much more the way of the spray counts than the units of chance, and how far an aim goes for its speed.
        private const float WEIGHT_OF_WAY = 1.5f;
        private const float AIM_BY_SPEED = 1.5f;
        private const float FAST = 10f;

        // How much of the spread goes by chance to each side: into the way, and into the place where it begins.
        private const float CHANCE_OF_WAY = 0.0125f;
        private const float CHANCE_OF_START = 0.05f;

        // For those that scatter.
        private const float SCATTERED_PUSH = 192f;
        private const float FIRST_RISE = 4f;
        private const int LOSS_STEPS = 10;
        private const float LOSS_STEP = 0.001f;
        private const float FAST_LOSS = 10f;
        private const float BURST_PUSH = 10f;

        private readonly Dice dice;

        public DropLauncher(Dice dice)
        {
            this.dice = dice;
        }

        /// <param name="index">The how manieth of its batch it is, from 0.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public Drop Launch(SprayRow row, SpraySource source, int index, float share)
        {
            var drop = new Drop { Start = source.PlaceAt(share, dice), Loss = row.Loss };
            if (row.IsBurst)
            {
                drop.Push = AnyWay() * (BURST_PUSH * row.Speed);
            }
            else if (row.Has(SprayBits.Scatters))
            {
                drop.Push = dice.Between(new Vector3(-SCATTERED_PUSH), new Vector3(SCATTERED_PUSH));
                drop.Aim = new Vector3(0f, 0f, FIRST_RISE * (1 << index));
                drop.Loss -= dice.Below(LOSS_STEPS) * LOSS_STEP * row.Spread;
            }
            else
            {
                float shift = CHANCE_OF_START * row.Spread;
                drop.Start += dice.Between(new Vector3(-shift, -shift, 0f), new Vector3(shift, shift, 0f));
                drop.Aim = AimOf(row, source, share);
            }

            drop.Loss *= row.Has(SprayBits.FadesFast) ? FAST_LOSS : 1f;
            drop.Quarters = row.Has(SprayBits.HasQuarters) ? dice.Below(QUARTERS) : 0;
            return drop;
        }

        private Vector3 AimOf(SprayRow row, SpraySource source, float share)
        {
            float most = CHANCE_OF_WAY * row.Spread * (source.Kind == SprayKind.Weather ? row.Speed : 1f);
            float across = row.Has(SprayBits.IsSureAcross) ? 0f : most;
            float up = row.Has(SprayBits.IsSureUpAndFlat) ? 0f : most;
            var chance = new Vector3(across, across, up);
            Vector3 way = source.WayAt(share) * WEIGHT_OF_WAY + dice.Between(-chance, chance);
            return Direction.TryMake(way, out Vector3 one)
                ? one * (AIM_BY_SPEED * row.Speed * (row.Has(SprayBits.IsFast) ? FAST : 1f)) : Vector3.Zero;
        }

        // Any point of a ball is as likely as the next.
        private Vector3 AnyWay()
        {
            float height = dice.Between(-1f, 1f);
            float level = MathF.Sqrt(1f - height * height);
            float around = dice.Between(0f, FULL_TURN);
            return new Vector3(level * MathF.Cos(around), level * MathF.Sin(around), height);
        }
    }
}

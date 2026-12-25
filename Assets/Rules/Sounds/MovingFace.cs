using System;
using Overdue.Models;

namespace Overdue.Sounds
{
    /// <summary>
    /// One face: where each of its channels is, where it goes, and how fast. What is asked for counts at once here, and
    /// comes into the record with the next time that passes.
    /// </summary>
    internal sealed class MovingFace
    {
        // The first channels are the mouth.
        private const int MOUTH = 10;

        // One that opens so fast is open at once, however short a frame is.
        private const float FASTEST = 1e6f;

        private readonly float[] record;
        private readonly Channel[] channels = new Channel[FaceChannel.COUNT];

        // Whether any channel has to be written.
        private bool isMoving;

        /// <param name="record">The face as the level has it, which this one writes.</param>
        public MovingFace(float[] record)
        {
            this.record = record;
            for (int index = 0; index < channels.Length; index++)
            {
                channels[index].Share = channels[index].Goal = record[index];
            }
        }

        public static bool Has(int channel) => channel >= 0 && channel < FaceChannel.COUNT;

        public void Open(int channel, float rate, float share)
        {
            float goal = WithinShares(share);
            Go(channel, Math.Min(channels[channel].Share, goal), goal, WithinRates(rate), false);
        }

        public void Shut(int channel, float rate, float share)
        {
            float speed = WithinRates(rate);
            float before = channels[channel].Share;
            if (speed > 0f)
            {
                Go(channel, WithinShares(share), 0f, speed, false);
            }
            else
            {
                Go(channel, before, before, 0f, false);
            }
        }

        public void ShutOthers(int channel, float rate)
        {
            bool isOfMouth = channel < MOUTH;
            int end = isOfMouth ? MOUTH : channels.Length;
            float speed = WithinRates(rate);
            for (int index = isOfMouth ? 0 : MOUTH; index < end; index++)
            {
                ref Channel other = ref channels[index];
                bool isShut = other.Share <= 0f && other.Goal <= 0f;
                if (index != channel && !isShut && !other.IsShutForAnother)
                {
                    // Without a rate it stays where it is, and nobody has shut it.
                    Go(index, other.Share, speed > 0f ? 0f : other.Share, speed, speed > 0f);
                }
            }
        }

        public void Clear(int channel) => Go(channel, 0f, 0f, 0f, false);

        /// <summary>Moves all channels on, and writes those that something was asked for.</summary>
        public void Pass(float seconds)
        {
            if (!isMoving)
            {
                return;
            }

            isMoving = false;
            for (int index = 0; index < channels.Length; index++)
            {
                ref Channel channel = ref channels[index];
                if (!channel.IsMoving)
                {
                    continue;
                }

                float way = channel.Rate * seconds;
                channel.Share = channel.Share < channel.Goal
                    ? Math.Min(channel.Share + way, channel.Goal)
                    : Math.Max(channel.Share - way, channel.Goal);
                channel.IsMoving = channel.Share != channel.Goal;
                isMoving |= channel.IsMoving;
                record[index] = channel.Share;
            }
        }

        private void Go(int channel, float share, float goal, float rate, bool isShutForAnother)
        {
            channels[channel] = new Channel
            {
                Share = share, Goal = goal, Rate = rate, IsShutForAnother = isShutForAnother, IsMoving = true,
            };
            isMoving = true;
        }

        private static float WithinShares(float share) => share > 0f ? Math.Min(share, 1f) : 0f;

        private static float WithinRates(float rate) => rate > 0f ? Math.Min(rate, FASTEST) : 0f;

        private struct Channel
        {
            /// <summary>How far it is open.</summary>
            public float Share;

            /// <summary>How far it will be open.</summary>
            public float Goal;

            public float Rate;

            /// <summary>Whether it is shut because another one of its group was asked for.</summary>
            public bool IsShutForAnother;

            /// <summary>Whether the record does not have yet what was asked for.</summary>
            public bool IsMoving;
        }
    }
}

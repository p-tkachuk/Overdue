using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>
    /// The sounds that lines of dialogs have begun at somebody: they can be ended there by their name, and heard higher
    /// as he comes nearer.
    /// </summary>
    internal sealed class SoundsAtSomebody
    {
        // One who comes nearer by so many units in a second is heard twice as high.
        private const float SPEED_FOR_TWICE = 9452f;

        private const float LOWEST_RATE = 0.01f;

        private readonly ISounds sounds;
        private readonly Heard heard;
        private readonly Clock clock;
        private readonly List<Begun> all = new List<Begun>();
        private readonly Predicate<Begun> isOver;

        public SoundsAtSomebody(ISounds sounds, Heard heard, Clock clock)
        {
            this.sounds = sounds;
            this.heard = heard;
            this.clock = clock;
            isOver = one => !sounds.IsHeard(one.Number);
        }

        /// <returns>The number of the sound; 0 when there is no such sound.</returns>
        public int Begin(in SoundCue cue)
        {
            ForgetOver();
            int number = sounds.Play(cue);
            if (number != 0)
            {
                all.Add(new Begun(number, cue.Name, cue.Source));
            }

            return number;
        }

        /// <summary>Ends at once those of a name at somebody.</summary>
        public void End(string name, Entity who)
        {
            foreach (Begun one in all)
            {
                if (one.Who == who && string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    sounds.End(one.Number);
                }
            }

            ForgetOver();
        }

        /// <summary>From now on a sound is higher as it comes nearer. A number of none here does nothing.</summary>
        public void HearComing(int number)
        {
            foreach (Begun one in all)
            {
                one.IsHeardComing |= one.Number == number;
            }
        }

        /// <summary>Lets go of those that have ended.</summary>
        public void ForgetOver() => all.RemoveAll(isOver);

        /// <summary>Bends those that are to be heard coming.</summary>
        public void Frame()
        {
            if (!(clock.RealSeconds > 0f))
            {
                return;
            }

            foreach (Begun one in all)
            {
                if (one.IsHeardComing)
                {
                    Bend(one);
                }
            }
        }

        private void Bend(Begun one)
        {
            Vector3 drawn = Vector3.Lerp(one.Who.PlaceBefore, one.Who.PlaceNext, clock.Share);
            float distance = Vector3.Distance(drawn, heard.Ear.Place);
            float speed = ((one.Distance ?? distance) - distance) / clock.RealSeconds;
            one.Distance = distance;
            float rate = Math.Max(1f + speed / SPEED_FOR_TWICE, LOWEST_RATE);
            if (rate != one.Rate && !float.IsNaN(rate) && !float.IsInfinity(rate))
            {
                one.Rate = rate;
                sounds.Bend(one.Number, rate, rate, 0f);
            }
        }

        private sealed class Begun
        {
            public Begun(int number, string name, Entity who)
            {
                Number = number;
                Name = name;
                Who = who;
            }

            public int Number { get; }

            public string Name { get; }

            public Entity Who { get; }

            public bool IsHeardComing { get; set; }

            /// <summary>How far he was from the ear in the frame before; null when nobody has looked yet.</summary>
            public float? Distance { get; set; }

            /// <summary>How high it is heard now.</summary>
            public float Rate { get; set; } = 1f;
        }
    }
}

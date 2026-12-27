using System.Linq;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Battles
{
    /// <summary>
    /// The ring that spreads from somebody who strikes, when the script of his blow says so. The numbers of the blow
    /// wait for it. There is one at a time.
    /// </summary>
    internal sealed class BlowRing
    {
        private const float SECONDS_IN_TICK = 0.1f;
        private const int MOST_TICKS = 100;
        private const string CRY = "_pain.wav";
        private const float CRY_VOLUME = 0.5f;

        private readonly RunningDeeds deeds;
        private readonly DeedNumbers numbers;
        private readonly ISounds sounds;

        // The blow to which it belongs; null while it is off.
        private RunningDeed deed;
        private float speed;
        private float radius;
        private int ticks;

        public BlowRing(RunningDeeds deeds, DeedNumbers numbers, ISounds sounds)
        {
            this.deeds = deeds;
            this.numbers = numbers;
            this.sounds = sounds;
        }

        /// <summary>
        /// It begins now, if a blow goes on. When it does so once more in the same blow, it comes to nobody again.
        /// </summary>
        /// <param name="unitsInSecond">How fast it gets wider.</param>
        public void Spread(float unitsInSecond)
        {
            RunningDeed blow = deeds.Last(one => one.RingStops != null);
            if (blow != null)
            {
                (deed, speed, radius, ticks) = (blow, unitsInSecond, 0f, 0);
            }
        }

        /// <summary>It is off from now on.</summary>
        /// <returns>Whether it was on.</returns>
        public bool PutOff()
        {
            bool wasOn = deed != null && deeds.GoesOn(deed);
            deed = null;
            return wasOn;
        }

        /// <summary>The same as a deed ends, if it is the ring of this one.</summary>
        public bool PutOff(RunningDeed ended) => deed == ended && PutOff();

        /// <summary>It gets wider, and whoever is within it now shows what has happened to him.</summary>
        public void Tick()
        {
            if (deed == null || !deeds.GoesOn(deed) || ticks == MOST_TICKS)
            {
                return;
            }

            ticks++;
            radius += speed * SECONDS_IN_TICK;
            foreach (RingStop stop in deed.RingStops.Where(one => radius > one.Distance).ToArray())
            {
                deed.RingStops.Remove(stop);
                ComeTo(stop);
            }
        }

        private void ComeTo(RingStop stop)
        {
            if (stop.Number != null)
            {
                numbers.RiseAnew(stop.Number);
            }

            string cry = DeedClass.Script(stop.Who, DeedClass.Of(stop.Who) + CRY);
            sounds.Play(new SoundCue(cry, stop.Who.Body, CRY_VOLUME));
        }
    }
}

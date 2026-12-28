using System;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// Whom the figures and the skills show, since when, and with whom he is compared: with himself as he would be with
    /// something else on.
    /// </summary>
    internal sealed class ShownMember
    {
        // In which the bars of the figures fill up.
        private const double FILLING_SECONDS = 1.0;

        private readonly WornGear gear;
        private readonly Clock clock;

        private double shownAt;
        private double knownSince;
        private Slot slot;

        public ShownMember(WornGear gear, Clock clock)
        {
            this.gear = gear;
            this.clock = clock;
        }

        public Story Story { get; private set; }

        /// <summary>Null for nobody.</summary>
        public Member Member { get; private set; }

        /// <summary>
        /// The member as he would be; null for nothing to compare. His device is shown even when
        /// <see cref="IsCompared"/> is not so.
        /// </summary>
        public Member Other { get; private set; }

        /// <summary>
        /// Whether the figures are held against those of the other. They are not for another device, nor when the
        /// player takes something off and nothing is left that could have an effect on them.
        /// </summary>
        public bool IsCompared
        {
            get
            {
                if (Other == null || slot == Slot.Weapon)
                {
                    return Other != null;
                }

                return (gear.Has(Other, Slot.Shield) || gear.Has(Other, Slot.Aux))
                    && !(slot == Slot.Mystech && gear.Has(Other, Slot.Mystech));
            }
        }

        /// <summary>How far the bars of the figures have filled up since he was shown last, from 0 to 1.</summary>
        public float Grown => (float)Math.Min(1.0, (clock.RealNow - shownAt) / FILLING_SECONDS);

        /// <summary>For how many seconds he has been the one that is shown, however often.</summary>
        public double SecondsKnown => clock.RealNow - knownSince;

        public void Show(Story story, Member member)
        {
            shownAt = clock.RealNow;
            if (member != Member)
            {
                knownSince = clock.RealNow;
            }

            Story = story;
            Member = member;
            Other = null;
        }

        public void Compare(Member changed, Slot changedSlot)
        {
            Other = Member == null ? null : changed;
            slot = changedSlot;
        }
    }
}

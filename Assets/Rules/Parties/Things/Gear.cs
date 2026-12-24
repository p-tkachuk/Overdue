using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>Puts things on members and takes them off.</summary>
    internal sealed class Gear
    {
        private readonly IGameRecords records;
        private readonly Goods goods;
        private readonly MemberFigures figures;

        public Gear(IGameRecords records, Goods goods, MemberFigures figures)
        {
            this.records = records;
            this.goods = goods;
            this.figures = figures;
        }

        public static bool CanWear(Member member, GameRecord thing) =>
            Slots.Of(thing) != null && !IsForAnother(member, thing);

        /// <summary>Whether a thing is for a single character, who is not this member.</summary>
        public static bool IsForAnother(Member member, GameRecord thing) =>
            thing.Says(RecordWords.USABLE_BY) && !thing.Is(RecordWords.USABLE_BY, member.Name);

        /// <summary>Puts one of a carried thing on. What is too much in its place then goes back.</summary>
        /// <returns>False, and nothing done, when it is no gear or is not carried.</returns>
        public bool PutOn(Party party, Member member, Thing carried)
        {
            Slot? slot = Slots.Of(records.Find(carried.Name));
            if (slot == null || !Goods.IsCarried(party, carried))
            {
                return false;
            }

            // Of two auxiliary things the first one stays.
            IReadOnlyList<Thing> before = records.WornIn(slot.Value, member);
            Exchange(party, member, before.Skip(Slots.PlacesOf(slot.Value) - 1).ToArray(), carried);
            return true;
        }

        /// <summary>Takes something off, back to what is carried.</summary>
        public void TakeOff(Party party, Member member, Thing worn)
        {
            if (member.Worn.Contains(worn))
            {
                GiveBack(party, member, worn);
                figures.WorkOut(member);
            }
        }

        /// <summary>
        /// Puts one of a carried thing on in place of others. The figures are worked out only at the end, so that the
        /// shields stay up when one cell follows another.
        /// </summary>
        /// <param name="off">Things that the member wears.</param>
        /// <param name="on">Gear that is carried.</param>
        public void Exchange(Party party, Member member, IReadOnlyList<Thing> off, Thing on)
        {
            Thing taken = Goods.TakeOne(party, on);
            foreach (Thing worn in off)
            {
                GiveBack(party, member, worn);
            }

            Wear(member, taken);
            figures.WorkOut(member);
        }

        /// <summary>A copy of a member without one worn thing and with another thing put on.</summary>
        /// <param name="off">Null for none, as for one that is not worn.</param>
        /// <param name="on">Null for none, as for one that is no gear.</param>
        public Member With(Member member, Thing off, Thing on)
        {
            Member copy = member.Copy();
            int index = off == null ? -1 : member.Worn.IndexOf(off);
            bool isPutOn = on != null && Slots.Of(records.Find(on.Name)) != null;
            if (index >= 0)
            {
                TakeFrom(copy, copy.Worn[index]);
            }

            if (isPutOn)
            {
                Wear(copy, on.Copy(1));
            }

            if (index >= 0 || isPutOn)
            {
                figures.WorkOut(copy);
            }

            return copy;
        }

        private void GiveBack(Party party, Member member, Thing worn)
        {
            TakeFrom(member, worn);

            // A place has one thing in it, whatever a save says.
            worn.Count = 1;
            goods.Put(party, worn);
        }

        private void TakeFrom(Member member, Thing worn)
        {
            member.Worn.Remove(worn);
            GameRecord record = records.Find(worn.Name);
            if (Slots.Of(record) == Slot.Shield)
            {
                CellCharge.ToCell(member, worn, record);
            }
        }

        private void Wear(Member member, Thing thing)
        {
            GameRecord record = records.Find(thing.Name);
            if (Slots.Of(record) == Slot.Shield)
            {
                CellCharge.ToMember(member, thing, record);
            }

            member.Worn.Add(thing);
        }
    }
}

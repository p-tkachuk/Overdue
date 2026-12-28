using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The rules of things: carrying, wearing and using them. The facts are in the records, <see cref="Party"/>,
    /// <see cref="Member"/> and <see cref="Thing"/>, which these methods change. Kept by the part Parties; asked by
    /// Orders, Shops, Battles, MysTech, Screens and Skills.
    /// </summary>
    public interface IThings
    {
        /// <summary>Gives the party new things of a name.</summary>
        /// <returns>False, and nothing given, when the game's data has no such thing.</returns>
        bool Give(Party party, string name, int count = 1);

        /// <summary>Takes things of a name from those carried, or as many as there are.</summary>
        /// <returns>How many it took.</returns>
        int Take(Party party, string name, int count = 1);

        /// <summary>Puts what is carried in the order of the shown names, for good.</summary>
        void Sort(Party party);

        /// <summary>The name that the player sees.</summary>
        string ShownName(Thing thing);

        /// <summary>What a text of effects says, in its order.</summary>
        IReadOnlyList<Effect> Effects(string text);

        /// <summary>The effects of what a member wears, in the order in which it was put on.</summary>
        IReadOnlyList<Effect> EffectsOf(Member member);

        /// <summary>
        /// Where a thing is worn; null for one that nobody can wear. May be asked from any thread.
        /// </summary>
        Slot? SlotOf(GameRecord thing);

        /// <summary>Whether a thing can be worn, and by this member.</summary>
        bool CanWear(Member member, GameRecord thing);

        /// <summary>
        /// Puts one of a carried thing on a member, whomever it is for: a dialog may do that, and a screen asks
        /// <see cref="CanWear"/> first. What was in its place is carried again.
        /// </summary>
        /// <param name="carried">One of the party's things.</param>
        /// <returns>False, and nothing done, when it is no gear or is not carried.</returns>
        bool PutOn(Party party, Member member, Thing carried);

        /// <summary>Takes something off, back to what is carried.</summary>
        /// <param name="worn">One of the things that the member wears.</param>
        void TakeOff(Party party, Member member, Thing worn);

        /// <summary>
        /// The member as he would be with something else on: a copy with the figures worked out. Nothing that is there
        /// changes, neither now nor when the copy does.
        /// </summary>
        /// <param name="off">One of the things worn, to be left out; null for none.</param>
        /// <param name="on">A thing to be put on without anything else going off; null for none.</param>
        Member With(Member member, Thing off, Thing on);

        /// <summary>Puts the best of what is worn and carried on a member.</summary>
        /// <param name="worthOfDevice">
        /// What the inside of a MysTech device is worth to this member; null for a device that is not to be put on. For
        /// the one that he wears null counts as 0.
        /// </param>
        void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice);

        /// <summary>How a thing compares with what a member wears in its place, without regard to its price.</summary>
        Liking Likes(Member member, GameRecord thing);

        /// <summary>Whether a member can use a thing now, outside of a battle.</summary>
        Usability CanUse(Member member, GameRecord thing);

        /// <summary>A member uses a carried thing outside of a battle, and one of it is gone.</summary>
        /// <param name="entry">The entry of a dialog that is to run now, as the thing's record writes it; null for
        /// none.</param>
        /// <returns>False, and nothing done, when the member cannot use it now or it is not carried.</returns>
        bool Use(Party party, Member member, string name, out string entry);

        /// <summary>Lets effects work on a member outside of a battle: health and NRG that they give.</summary>
        /// <returns>Whether anything has changed.</returns>
        bool Affect(Member member, IEnumerable<Effect> effects);

        /// <summary>Adds NRG to a member's shield cell, or takes some away.</summary>
        void AddNrg(Member member, float amount);

        /// <summary>Puts so many shields up, between none and the most.</summary>
        void SetShields(Member member, int shields);
    }

    /// <summary>One effect of a text such as "add_block=17;prot_slow=1".</summary>
    public readonly struct Effect
    {
        public Effect(string name, float amount)
        {
            Name = name;
            Amount = amount;
        }

        /// <summary>In small letters.</summary>
        public string Name { get; }

        /// <summary>0 when the text gives none.</summary>
        public float Amount { get; }
    }

    /// <summary>Where gear is worn, in the order of the screens. There are two places for auxiliary things.</summary>
    public enum Slot
    {
        Weapon,
        Mystech,
        Shield,
        Aux,
    }

    public enum Liking
    {
        Same,
        Better,
        Worse,
        CannotWear,
    }

    public enum Usability
    {
        /// <summary>It is nothing that this member uses outside of battles, so no list for that shows it.</summary>
        Never,

        /// <summary>It is, but it would do nothing now.</summary>
        NotNow,
        Now,
    }
}

using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The rules of who is in the party and of a member's figures. The facts are in the records, <see cref="Party"/>
    /// and <see cref="Member"/>, which these methods change; the rules keep nothing of a story themselves. Kept by the
    /// part Parties; asked by Dialogs, Orders, Battles, MysTech, Screens, Shops and Play.
    /// </summary>
    public interface IMembers
    {
        /// <summary>
        /// The record of a character. One that has none yet gets a new one, among the party's others.
        /// </summary>
        /// <returns>Null when the game's data has no such character.</returns>
        Member Meet(Party party, string name);

        /// <summary>Takes a character into the party. The first one leads it.</summary>
        /// <returns>Whether the character is in it now. A full party takes nobody.</returns>
        bool Join(Party party, string name);

        /// <summary>Takes a member from the party. The record stays, among the others.</summary>
        void Leave(Party party, string name);

        /// <summary>Gives the lead to a character, who joins first when not in the party.</summary>
        /// <returns>Whether the character leads now.</returns>
        bool Lead(Party party, string name);

        /// <summary>Gives the lead to the member who joined after the leader; after the last comes the first.</summary>
        void LeadNext(Party party);

        /// <summary>The experience that a level takes. A part of a level lies between two whole ones.</summary>
        int ExperienceAt(float level);

        /// <summary>The level that an amount of experience gives.</summary>
        int LevelAt(int experience);

        /// <summary>The attributes of a character or a monster at a level.</summary>
        Attributes AttributesAt(string name, int level);

        /// <summary>Gives a member the experience of another level, higher or lower.</summary>
        void SetLevel(Member member, int level);

        /// <summary>Gives everybody with a record at least the experience of a level.</summary>
        void RaiseAll(Party party, float level);

        /// <summary>Adds experience, which can bring a level.</summary>
        void Gain(Member member, int experience);

        /// <summary>
        /// Works a member's figures out from experience, gear and skills, for whoever has changed one of these. The
        /// other methods here and in <see cref="IThings"/> do it themselves.
        /// </summary>
        void WorkOut(Member member);

        /// <summary>
        /// Takes from everybody with a record what health and NRG is above the most, as a dialog can set any number,
        /// and leaves a little health to all. Asked by Play in every frame without a battle. In one, what a dialog
        /// has set stays until somebody is hit or healed, and shields count.
        /// </summary>
        void Limit(Party party);

        /// <summary>
        /// The figures that a battle goes by and that the screens show, for a member and for a monster alike.
        /// </summary>
        /// <param name="bodyBonus">A member's <see cref="Member.BodyBonus"/>; a monster has 0.</param>
        /// <param name="mindBonus">A member's <see cref="Member.MindBonus"/>; a monster has 0.</param>
        /// <param name="effects">What is on him: the gear's effects, and in a battle others.</param>
        BattleFigures Figures(Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects);

        /// <summary>Gives a battle skill to the character it belongs to, in the party or not.</summary>
        /// <returns>False when the data does not have the skill, or its owner has no record.</returns>
        bool Learn(Party party, string skill);

        /// <summary>Takes a battle skill away from the first in the party who has it.</summary>
        void Forget(Party party, string skill);
    }

    /// <summary>What a battle goes by. Whole numbers, as the screens show them.</summary>
    public readonly struct BattleFigures
    {
        public BattleFigures(int beat, int block, int mysticBeat, int mysticBlock, int beefiness, int speed)
        {
            Beat = beat;
            Block = block;
            MysticBeat = mysticBeat;
            MysticBlock = mysticBlock;
            Beefiness = beefiness;
            Speed = speed;
        }

        public int Beat { get; }

        public int Block { get; }

        public int MysticBeat { get; }

        public int MysticBlock { get; }

        public int Beefiness { get; }

        public int Speed { get; }
    }
}

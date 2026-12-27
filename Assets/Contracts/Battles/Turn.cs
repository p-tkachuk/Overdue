using Overdue.Mystech;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// What somebody does in his turn. The player's choice comes in as one, made by the screen, and waits in
    /// <see cref="Battle.Waiting"/> for its time. Nobody changes it.
    /// </summary>
    public sealed class Turn
    {
        private Turn(Deed deed, Fighter who, Fighter at, Spot to, GameRecord record, int row, int times)
        {
            Deed = deed;
            Who = who;
            At = at;
            To = to;
            Record = record;
            Row = row;
            Times = times;
        }

        /// <summary>He strikes somebody, or shoots at him when he does not stand beside him.</summary>
        public static Turn Strike(Fighter who, Fighter at) => new Turn(Deed.Attack, who, at, null, null, 0, 0);

        /// <summary>He steps to a spot to which a way leads from his.</summary>
        public static Turn Step(Fighter who, Spot to) => new Turn(Deed.Move, who, null, to, null, 0, 0);

        /// <summary>He uses something that the party carries.</summary>
        public static Turn Item(Fighter who, Fighter at, GameRecord item) =>
            new Turn(Deed.Item, who, at, null, item, 0, 0);

        /// <summary>He uses a battle skill.</summary>
        /// <param name="at">Null for a skill that is aimed at nobody.</param>
        public static Turn Skill(Fighter who, Fighter at, GameRecord skill) =>
            new Turn(Deed.Skill, who, at, null, skill, 0, 0);

        /// <summary>He casts a spell of the MysTech device that he wears.</summary>
        /// <param name="row">What <see cref="SpellRow.Row"/> says.</param>
        /// <param name="times">What <see cref="SpellPower.Times"/> says.</param>
        public static Turn Spell(Fighter who, Fighter at, int row, int times) =>
            new Turn(Deed.Mystech, who, at, null, null, row, times);

        /// <summary>He uses what is at a spot.</summary>
        public static Turn Use(Fighter who, Spot at) => new Turn(Deed.Use, who, null, at, null, 0, 0);

        /// <summary>He does what his tactics say when his turn comes.</summary>
        public static Turn Own(Fighter who) => new Turn(Deed.Own, who, null, null, null, 0, 0);

        public Deed Deed { get; }

        public Fighter Who { get; }

        /// <summary>At whom it is aimed; null for nobody.</summary>
        public Fighter At { get; }

        /// <summary>For a step and for something to be used: the spot. Null else.</summary>
        public Spot To { get; }

        /// <summary>For an item or a skill: its record. Null else.</summary>
        public GameRecord Record { get; }

        public int Row { get; }

        public int Times { get; }
    }

    /// <summary>The kinds of turns: what the player can choose, and that somebody chooses for himself.</summary>
    public enum Deed
    {
        Attack,
        Move,
        Item,
        Mystech,
        Skill,
        Use,
        Own,
    }
}

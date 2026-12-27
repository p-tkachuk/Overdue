using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>
    /// By what somebody whom the player does not command chooses what to do: rules that are looked through from the
    /// first on, until one holds. Nobody changes it. Made by the part Battles; asked by its running battle.
    /// </summary>
    public sealed class Tactics
    {
        public Tactics(IReadOnlyList<Rule> rules) => Rules = rules;

        /// <summary>In the order of the file.</summary>
        public IReadOnlyList<Rule> Rules { get; }
    }

    /// <summary>
    /// One rule: what has to be so, and what is done then. It has moves or rules inside it, never both.
    /// </summary>
    public sealed class Rule
    {
        public Rule(
            IReadOnlyList<Condition> conditions, bool isAnyEnough, IReadOnlyList<Move> moves, IReadOnlyList<Rule> inner)
        {
            Conditions = conditions;
            IsAnyEnough = isAnyEnough;
            Moves = moves;
            Inner = inner;
        }

        /// <summary>At least one.</summary>
        public IReadOnlyList<Condition> Conditions { get; }

        /// <summary>Whether it holds as soon as one condition does; else all have to.</summary>
        public bool IsAnyEnough { get; }

        /// <summary>What is done, in the order of the file; empty for a rule with others inside.</summary>
        public IReadOnlyList<Move> Moves { get; }

        /// <summary>
        /// Rules that are looked through when this one holds. When none of them does, it goes on behind this one.
        /// </summary>
        public IReadOnlyList<Rule> Inner { get; }
    }

    /// <summary>Something that is so or not.</summary>
    public sealed class Condition
    {
        /// <param name="variable">Null but for <see cref="Topic.Variable"/>.</param>
        public Condition(Topic topic, Comparison comparison, int number, string variable)
        {
            Topic = topic;
            Comparison = comparison;
            Number = number;
            Variable = variable;
        }

        public Topic Topic { get; }

        /// <summary>How the topic is held against the number. Means nothing for one without a number.</summary>
        public Comparison Comparison { get; }

        public int Number { get; }

        /// <summary>The name of a variable of the dialogs, as it is written; null for the other topics.</summary>
        public string Variable { get; }
    }

    /// <summary>What a condition is about. Enemies and friends are those of the one who chooses.</summary>
    public enum Topic
    {
        /// <summary>It is always so. It has no number.</summary>
        Always,

        /// <summary>His health.</summary>
        Health,

        /// <summary>His health in hundredths of the most he can have.</summary>
        HealthShare,

        /// <summary>How many living enemies stand on the spots to which a way leads from his.</summary>
        EnemiesBeside,

        /// <summary>How many living enemies there are.</summary>
        Enemies,

        /// <summary>How many living friends there are besides himself.</summary>
        Friends,

        /// <summary>Whether an enemy has a clear line to his spot. It has no number.</summary>
        IsSeen,

        /// <summary>A variable of the dialogs, whose fraction does not count.</summary>
        Variable,
    }

    public enum Comparison
    {
        Less,
        Equal,
        More,
        Unequal,
    }

    /// <summary>One thing that is done.</summary>
    public sealed class Move
    {
        public Move(MoveKind kind, int share, Aim aim, IReadOnlyList<string> words)
        {
            Kind = kind;
            Share = share;
            Aim = aim;
            Words = words;
        }

        public MoveKind Kind { get; }

        /// <summary>
        /// 0 for a move that is always made. Of those with another number one is drawn, and a higher one is likelier.
        /// </summary>
        public int Share { get; }

        /// <summary>At whom or what; <see cref="AimKind.Nobody"/> for the kinds that have no aim.</summary>
        public Aim Aim { get; }

        /// <summary>
        /// What else the file writes, without the quotes round it. <see cref="MoveKind"/> says what it is.
        /// </summary>
        public IReadOnlyList<string> Words { get; }
    }

    /// <summary>What can be done, and which <see cref="Move.Words"/> it has.</summary>
    public enum MoveKind
    {
        /// <summary>Nothing.</summary>
        Pass,

        /// <summary>
        /// Hits the aim from beside, and steps towards it as long as it is not. The record of the attack, or no word
        /// for his own.
        /// </summary>
        Beat,

        /// <summary>
        /// Hits the aim from afar, and steps towards it as long as there is no clear line or it is too far. The record
        /// of the attack, or no word for his own.
        /// </summary>
        Shoot,

        /// <summary>
        /// Hits the aim from beside or from afar, whichever he can, and else steps towards it. The record of the
        /// attack, or no word for his own.
        /// </summary>
        Attack,

        /// <summary>Takes a step to a free spot, whichever chance gives.</summary>
        Wander,

        /// <summary>Takes a step towards the aim.</summary>
        Approach,

        /// <summary>
        /// Brings somebody new. The name of his record, the number of a spot, the script that shows it, and for some an
        /// entry of the dialogs.
        /// </summary>
        Bring,

        /// <summary>Puts effects on the aim. Their text.</summary>
        Affect,

        /// <summary>Runs an entry of the dialogs. Its name.</summary>
        Invoke,

        /// <summary>Sets a number of the dialogs. The name of the variable, and what is worked out for it.</summary>
        SetNumber,

        /// <summary>
        /// Sets a text of the dialogs. The name of the variable, and that of another whose text it gets.
        /// </summary>
        SetText,

        /// <summary>He has another turn at once.</summary>
        GoAgain,

        /// <summary>
        /// Takes a step towards the nearest free spot to which at least one enemy has no clear line; none when no enemy
        /// has one to his own spot.
        /// </summary>
        Hide,
    }

    /// <summary>At whom or what something is aimed.</summary>
    public readonly struct Aim
    {
        public Aim(AimKind kind, AimChoice choice = AimChoice.Any, string key = null, string value = null)
        {
            Kind = kind;
            Choice = choice;
            Key = key;
            Value = value;
        }

        public AimKind Kind { get; }

        /// <summary>Which of several enemies.</summary>
        public AimChoice Choice { get; }

        /// <summary>For a <see cref="AimKind.Block"/>: the key by which it is found, "uid" for its number.</summary>
        public string Key { get; }

        /// <summary>
        /// For a <see cref="AimKind.Block"/>: what stands under the key. After a "@" follows, with it, the name of a
        /// variable of the dialogs that has it.
        /// </summary>
        public string Value { get; }
    }

    public enum AimKind
    {
        Nobody,
        Himself,

        /// <summary>An enemy to whose spot a way leads from his.</summary>
        EnemyBeside,

        /// <summary>One of the enemies to whom he has the shortest way.</summary>
        NearestEnemy,

        /// <summary>Any enemy.</summary>
        AnyEnemy,

        /// <summary>A block of the battle, which can be a spot with nobody on it.</summary>
        Block,
    }

    public enum AimChoice
    {
        /// <summary>It does not matter which.</summary>
        Any,
        LeastHealth,
        MostHealth,
    }
}

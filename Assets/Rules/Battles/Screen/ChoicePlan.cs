namespace Overdue.Battles
{
    /// <summary>
    /// What somebody is to do to a target that the player still has to say, with what was taken for it. It is asked
    /// anew for whoever is asked, as that can change in the middle of a choice.
    /// </summary>
    internal abstract class ChoicePlan
    {
        public abstract ChoiceKind Kind { get; }

        /// <summary>Whether there is anything to do it with; else it judges nobody.</summary>
        public abstract bool IsThere { get; }

        /// <summary>Whether all who live on the side of the target are meant.</summary>
        public virtual bool HasArea => false;

        /// <summary>Whether a sound says that it is chosen, or cannot be done.</summary>
        public virtual bool IsHeard => true;

        /// <summary>Whether it can be done to somebody, and what is said of that.</summary>
        public abstract ChoiceVerdict Judge(Fighter user, Fighter target);

        /// <summary>Whether it would do good to him.</summary>
        public abstract bool IsKindTo(Fighter target);

        /// <summary>Whether somebody to whom it is refused does not count as aimed at.</summary>
        public abstract bool ForgetsRefused(Fighter target);

        /// <summary>The turn that comes of it, as everything is now; null when it cannot be done any more.</summary>
        public abstract Turn TurnAt(Fighter user, Fighter target);
    }

    /// <summary>One that was taken from a list. By a number it is aimed at somebody at once.</summary>
    internal abstract class ChoicePlanOfList : ChoicePlan
    {
        /// <summary>
        /// Whether the first aim can be at him. That is easier than what <see cref="ChoicePlan.Judge"/> asks.
        /// </summary>
        public abstract bool CanBeFirst(Fighter user, Fighter target);

        /// <summary>What <see cref="ChoicePlan.IsKindTo"/> is for the first aim.</summary>
        public virtual bool IsKindToFirst(Fighter target) => target.Side == Side.Party;

        /// <summary>Whether the first one counts as aimed at, for the next aim that goes beyond the party.</summary>
        public virtual bool CountsFirst(Fighter target) => true;

        /// <summary>What is said of the first one.</summary>
        public abstract ChoiceVerdict JudgeFirst(Fighter user, Fighter target);
    }

    /// <summary>What comes of an aim, and the words for it.</summary>
    internal readonly struct ChoiceVerdict
    {
        /// <param name="words">The name of the text.</param>
        /// <param name="values">What is put into it.</param>
        public ChoiceVerdict(Aimed aimed, string words, params object[] values)
        {
            Aimed = aimed;
            Words = words;
            Values = values;
        }

        public Aimed Aimed { get; }

        public string Words { get; }

        public object[] Values { get; }
    }
}

using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Shops
{
    /// <summary>
    /// The rules of quests, and of what experience is worth in the part of the story that is played. The facts are in
    /// the story's records, <see cref="Quests"/> and <see cref="LevelWorth"/>, which these methods change. Kept by the
    /// part Shops; asked by Orders and Screens.
    /// </summary>
    public interface IQuests
    {
        /// <summary>Gives the party a quest, with those that come with it. One that was given before stays.</summary>
        void Give(Quests quests, string name);

        /// <summary>
        /// Marks a quest and its parts as done, and gives the members of the party the experience for each. Nothing
        /// happens for one that was not given or is done already.
        /// </summary>
        void Complete(Story story, string name);

        /// <summary>Takes a quest away, as if it had never been given. Its parts stay.</summary>
        void Cancel(Quests quests, string name);

        /// <summary>What there is to do, as a list of goals shows it.</summary>
        /// <param name="area">
        /// Of which area, by the name that the quests' records have for it; null for all areas. Goals that belong to no
        /// area in particular are always there.
        /// </param>
        IReadOnlyList<Goal> Goals(Quests quests, string area = null);

        /// <summary>Begins another part of the story: from now on experience is worth what a record says.</summary>
        /// <param name="name">The name of a level's record.</param>
        /// <returns>False, and nothing changed, when the game's data has no such record.</returns>
        bool SetWorth(LevelWorth worth, string name);
    }

    /// <summary>
    /// A quest that is not done, as the player reads of it, or a part that is done but has some below it that are not.
    /// </summary>
    public sealed class Goal
    {
        public Goal(string name, string text, IReadOnlyList<Goal> parts)
        {
            Name = name;
            Text = text;
            Parts = parts;
        }

        /// <summary>The quest's name, which the player does not see.</summary>
        public string Name { get; }

        /// <summary>
        /// What there is to do. Null for a part that is done: no line is shown for it, but its parts stand as far in as
        /// below any other.
        /// </summary>
        public string Text { get; }

        /// <summary>What of it is to be done first. Shown below it and further in, when the player asks.</summary>
        public IReadOnlyList<Goal> Parts { get; }
    }
}

using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// What was taken to be done to somebody, one of each kind. Usually there is one alone, but what a choice has taken
    /// that was cut off is still there in the next one, also in the next battle, unless that is mended.
    /// </summary>
    internal sealed class ChoiceTaken
    {
        // By their kinds, as they count one before the other.
        private readonly SortedDictionary<ChoiceKind, ChoicePlan> plans =
            new SortedDictionary<ChoiceKind, ChoicePlan>();

        /// <summary>By this one everybody is judged, whatever the command is; null for none.</summary>
        public ChoicePlan First => plans.Values.FirstOrDefault(one => one.IsThere);

        /// <summary>In place of the one of its kind that was taken before.</summary>
        public void Take(ChoicePlan plan) => plans[plan.Kind] = plan;

        public void Drop(ChoiceKind kind) => plans.Remove(kind);

        public void Clear() => plans.Clear();
    }

    /// <summary>What can be taken. The first of these counts when there are more.</summary>
    internal enum ChoiceKind
    {
        Thing,
        Skill,
        Weapon,
        Device,
    }
}

using System;

namespace Overdue.Levels
{
    /// <summary>Lets other parts ask about conditions. It keeps nothing between two questions.</summary>
    public sealed class Conditions : IConditions
    {
        /// <inheritdoc/>
        /// <remarks>One without words, null too, is not met: a model's file can have such a one.</remarks>
        public bool IsMet(string condition, Func<string, float> variable) =>
            !string.IsNullOrEmpty(condition) && Condition.IsMet(condition, variable);
    }
}

using System;

namespace Overdue.Levels
{
    /// <summary>
    /// Conditions about the variables of the dialogs, as maps write them about their things and models about their looks.
    /// Kept by the part Levels, one for the program; asked by whoever draws the models.
    /// </summary>
    public interface IConditions
    {
        /// <summary>Whether a condition is met now. May be asked from any thread.</summary>
        /// <param name="condition">Such as "mystech_active==1". One that cannot be read to its end is not met.</param>
        /// <param name="variable">As <see cref="Arrival.Variable"/>; null when all are 0.</param>
        bool IsMet(string condition, Func<string, float> variable);
    }
}

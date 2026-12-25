using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Leading
{
    /// <summary>How far away something may be to be chosen.</summary>
    internal static class Reach
    {
        // From the leader's feet to where the line met it, in units.
        private const float USUAL = 180;
        private const float FAR = 750;

        // The part of the line that is near enough: for the key, and for a thing to pick up that is pointed at.
        private const float OF_KEY = 0.11f;
        private const float TO_PICK_UP = 0.22f;

        // Whose skills reach far.
        private const string STILETTO = "character_stiletto";
        private const string DEMOCRATUS = "character_democratus";

        /// <summary>Whether the pointer can choose it.</summary>
        /// <param name="met">Where its line met it.</param>
        public static bool OfPointer(in Choice choice, in Meeting met, Entity leader, bool isForSkill)
        {
            if (choice.IsToPickUp && met.Share <= TO_PICK_UP)
            {
                return true;
            }

            float reach = isForSkill && HasFarSkill(leader) ? FAR : USUAL;
            return choice.HasEntry && Vector3.DistanceSquared(met.Place, leader.Place) < reach * reach;
        }

        /// <summary>Whether the key can choose it.</summary>
        /// <param name="met">Where its line met it.</param>
        public static bool OfKey(in Choice choice, in Meeting met) =>
            choice.IsPossible && (met.Share <= OF_KEY || choice.IsMadeForUse);

        private static bool HasFarSkill(Entity leader)
        {
            string name = leader.Kind?.Name;
            return string.Equals(name, STILETTO, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, DEMOCRATUS, StringComparison.OrdinalIgnoreCase);
        }
    }
}

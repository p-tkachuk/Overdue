using System;
using System.Collections.Generic;
using Overdue.Cutscenes;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>The actors of a playing script, by their numbers from 0.</summary>
    internal sealed class Cast
    {
        private readonly Role[] roles = new Role[CutsceneLimits.ACTORS];

        public Cast()
        {
            for (int actor = 0; actor < roles.Length; actor++)
            {
                roles[actor] = new Role();
            }
        }

        public int Count => roles.Length;

        public Role this[int actor] => roles[actor];

        public static bool IsActor(int number) => number >= 0 && number < CutsceneLimits.ACTORS;

        public bool Has(Entity entity) => Array.Exists(roles, role => role.Grip?.Entity == entity);

        /// <summary>
        /// The actor by whom the script has somebody for itself; null for none. There is never more than one, but
        /// others may have him beside that as one of the two between whom the script is played.
        /// </summary>
        public Role FindForItself(Entity entity) =>
            Array.Find(roles, role => role.Grip?.Entity == entity && role.Grip.IsForItself);

        /// <summary>
        /// Takes over the actors of the script before this one that this one has too, with all that is set for them.
        /// </summary>
        /// <param name="isUsed">Which actors this one has.</param>
        /// <returns>The others, as they were.</returns>
        public IReadOnlyList<Role> TakeOver(Cast before, Predicate<int> isUsed)
        {
            var others = new List<Role>();
            for (int actor = 0; actor < roles.Length; actor++)
            {
                if (isUsed(actor))
                {
                    roles[actor] = before.roles[actor];
                }
                else
                {
                    others.Add(before.roles[actor]);
                }
            }

            return others;
        }
    }
}

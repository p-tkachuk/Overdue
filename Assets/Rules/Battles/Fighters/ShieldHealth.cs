using System;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Shields in a battle: each is some health more for that time, and is paid out of the shield cell. They take the
    /// harm first.
    /// </summary>
    internal static class ShieldHealth
    {
        // The health that a shield is worth. It costs 1 NRG.
        private const float WORTH = 10f;

        /// <summary>Puts up as many as the cell pays for. What it has above its most is lost first.</summary>
        public static void PutUp(Member member)
        {
            member.Nrg = Math.Min(member.Nrg, member.MostNrg);
            member.Shields = Math.Min(member.Shields, Math.Max((int)member.Nrg, 0));
            if (member.Shields <= 0)
            {
                return;
            }

            float health = member.Shields * WORTH;
            member.Nrg -= member.Shields;
            member.MostNrg -= member.Shields;
            member.MostHealth += health;
            member.Health = Math.Min(member.Health + health, member.MostHealth);
        }

        /// <summary>
        /// Takes them down again and gives back what they have cost. Only the harm that was too much for them is left.
        /// </summary>
        public static void TakeDown(Member member)
        {
            if (member.Shields <= 0)
            {
                return;
            }

            float health = member.Shields * WORTH;
            float harm = MathF.Truncate(member.MostHealth - member.Health);
            member.Nrg += member.Shields;
            member.MostNrg += member.Shields;
            member.MostHealth -= health;
            member.Health = member.MostHealth - Math.Max(harm - health, 0f);
        }
    }
}

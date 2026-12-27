using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Has the figures of a fighter worked out, with all that is on him.</summary>
    internal sealed class FighterFigures
    {
        private readonly IMembers members;

        // Only for the time of a question, so that asking in every frame leaves no garbage.
        private readonly List<Effect> asked = new List<Effect>();

        public FighterFigures(IMembers members)
        {
            this.members = members;
        }

        public BattleFigures Of(Fighter fighter)
        {
            asked.Clear();
            for (int index = 0; index < fighter.Effects.Count; index++)
            {
                EffectOn effect = fighter.Effects[index];
                asked.Add(new Effect(effect.Name, effect.Amount));
            }

            Member member = fighter.Member;
            return members.Figures(member.Attributes, member.BodyBonus, member.MindBonus, asked);
        }
    }
}

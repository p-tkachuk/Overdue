using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The lists of battle skills: one for each of the party, the same for the whole battle.</summary>
    internal sealed class ChoiceSkills : ChoiceRows
    {
        private readonly ChoiceState state;
        private readonly ChoiceGear gear;
        private readonly ChoiceUses uses;
        private readonly ChoiceSight sight;
        private readonly ChoiceBouge bouge;
        private readonly ChoiceSounds sounds;
        private readonly IGameTexts texts;
        private readonly Dictionary<Fighter, IReadOnlyList<GameRecord>> skills =
            new Dictionary<Fighter, IReadOnlyList<GameRecord>>();

        private readonly Dictionary<Fighter, ChoiceList> lists = new Dictionary<Fighter, ChoiceList>();

        // Kept from one battle to the next.
        private int cost;

        public ChoiceSkills(
            ChoiceState state, ChoiceGear gear, ChoiceUses uses, ChoiceSight sight, ChoiceBouge bouge,
            ChoiceWords words, ChoiceSounds sounds, IGameTexts texts)
            : base(words)
        {
            this.state = state;
            this.gear = gear;
            this.uses = uses;
            this.sight = sight;
            this.bouge = bouge;
            this.sounds = sounds;
            this.texts = texts;
        }

        /// <summary>For the skill of which something was said last, if he can pay for it.</summary>
        public override ChoiceCost Cost => new ChoiceCost(cost, 0, 0);

        public void Begin()
        {
            skills.Clear();
            lists.Clear();
            foreach (Fighter one in state.Party)
            {
                IReadOnlyList<GameRecord> his = gear.SkillsOf(one);
                skills.Add(one, his);
                lists.Add(one, new ChoiceList(
                    texts.Text("BattleSkills"), his.Select(skill => new ListRow(skill.Name))));
            }
        }

        /// <summary>Whether he has a skill that costs no more than this.</summary>
        public bool HasOneFor(Fighter one, float most) =>
            skills[one].Any(skill => ChoiceGear.CostOf(skill) <= most);

        /// <summary>The skill that he has at a row; null for none.</summary>
        public GameRecord At(Fighter one, int row) => skills[one].ElementAtOrDefault(row);

        public override ChoiceList ListOf(Fighter one) => lists[one];

        public override void Follow(Fighter user)
        {
            List<ListRow> rows = lists[user].Box.Rows;
            for (int row = 0; row < rows.Count; row++)
            {
                rows[row].IsDim = ChoiceGear.CostOf(skills[user][row]) > bouge.WholeOf(user);
            }
        }

        public override ChoicePlanOfList Take(Fighter user, int place)
        {
            sounds.Select();
            cost = 0;
            GameRecord skill = At(user, place);
            return new ChoiceSkill(uses, sight, this, place, skill != null && CanPay(user, skill) ? skill : null);
        }

        protected override void SayRow(Fighter user, int row)
        {
            GameRecord skill = skills[user][row];
            if (CanPay(user, skill))
            {
                cost = ChoiceGear.CostOf(skill);
                Words.Say("ClickToUseBattleSkill", user.Member.Name, skill.Name);
            }
            else
            {
                cost = 0;
                Words.Say("NotEnoughBougeToUseSkill", user.Member.Name);
            }
        }

        protected override void SayNone(Fighter user)
        {
            cost = 0;
            Words.Say("SelectBattleSkill", user.Member.Name);
        }

        // What he really has counts here, not what his bar shows.
        private static bool CanPay(Fighter user, GameRecord skill) =>
            ChoiceGear.CostOf(skill) <= user.Member.Bouge;
    }
}
